// Runs menu.js in headless Edge (the same engine as Codex) and walks through the menu the way a
// user would: select, a host state while a row has the focus, delete, rename, drag, keyboard.
// The C# tests only check the page scripts' syntax; this catches errors that only show up when
// the script runs. Usage: node menu-smoke.js <menu.js> <msedge.exe>. Exit code 1 on a failure.
'use strict';
const fs = require('fs');
const os = require('os');
const path = require('path');
const http = require('http');
const { spawn } = require('child_process');

const [menuPath, edgePath] = process.argv.slice(2);
const script = fs.readFileSync(menuPath, 'utf8').replace('__CONFIG__', '{}');
const port = 9400 + Math.floor(Math.random() * 500);
const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'overture-smoke-'));
const edge = spawn(edgePath, ['--headless=new', '--remote-debugging-port=' + port, '--user-data-dir=' + profile,
  '--no-first-run', '--no-default-browser-check', 'data:text/html,<!doctype html><title>menu</title>'], { stdio: 'ignore' });
edge.on('error', error => { console.log('FAIL menu smoke test: Edge did not start: ' + error.message); finish(1); });
// Edge going away mid-run would otherwise leave nothing pending, and node would exit with 0.
edge.on('exit', () => { if (!finishing) { console.log('FAIL menu smoke test: Edge exited during the run'); finish(1); } });
let finishing = false;
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
// Ends the run if Edge stops answering, rather than hanging the build.
setTimeout(() => { console.log('FAIL menu smoke test: timed out'); finish(1); }, 60000).unref();

function targets() {
  return new Promise((resolve, reject) => {
    http.get('http://127.0.0.1:' + port + '/json/list', response => {
      let body = '';
      response.on('data', chunk => { body += chunk; });
      response.on('end', () => { try { resolve(JSON.parse(body)); } catch (error) { reject(error); } });
    }).on('error', reject);
  });
}

const state = {
  backgrounds: [
    { id: 'backgrounds/a.png', name: 'a', video: false, strength: 0.5 },
    { id: 'backgrounds/b.png', name: 'b', video: false, strength: 0.5 }
  ],
  intros: [{ id: 'intros/x.mp4', name: 'x', video: true, frames: 100, end: 4, loop: 0 }],
  background: 'backgrounds/a.png', intro: null, layout: 'card', strength: 0.5, message: ''
};
const S = s => JSON.stringify(s);
// Steps that check where the focus went use a row that is not the selected one: a broken restore
// falls back to the selected row, and must not look like a working one.
const withB = Object.assign({}, state, { background: 'backgrounds/b.png' });
const ROOT = "[...document.querySelectorAll('*')].find(e => e.shadowRoot && e.shadowRoot.querySelector('.panel')).shadowRoot";
const TRIGGER = "[...document.querySelectorAll('*')].find(e => e.shadowRoot && e.shadowRoot.querySelector('.trigger')).shadowRoot.querySelector('.trigger')";
// Open and not fading out: a closing panel stays unhidden for 160 ms.
const OPEN = '(p => !p.hidden && !p.classList.contains("closing"))(R.querySelector(".panel"))';
const TICK = 'await new Promise(r => setTimeout(r, 30));';
// Whether an element can be seen: hidden either by display or by being collapsed and transparent.
const SEEN = 'const seen = e => { const c = getComputedStyle(e); return c.display !== "none" && c.opacity !== "0"; }; ';
const focusKey = 'const a = R.activeElement; return a && a.getAttribute("data-focus");';
const row = id => 'R.querySelector(\'.row[data-id="' + id + '"]\')';

// [what, page code returning a value, the expected value]
const steps = [
  ['the menu opens', TRIGGER + '.click(); return R.querySelector(".panel").hidden;', false],
  ['clicking 无 turns the background off', 'const mark = window.sent.length; ' +
    'R.querySelector(\'[data-focus="row:background:"]\')' +
    '.click(); const sent = window.sent.slice(mark).filter(m => m.type === "select-background").pop(); ' +
    'window.__overture.menu.setState(' + S(state) + '); return sent ? [sent.id] : "nothing sent";', [null]],
  // A real mouse click, which also focuses the row: once the mouse leaves, the selected row shows
  // its check, not the rename and delete buttons (those follow the keyboard focus only).
  ['a row clicked with the mouse shows its check once the mouse leaves', async (page, send) => {
    const box = await page('const b = ' + row('backgrounds/b.png') + '.getBoundingClientRect(); return [b.x + 30, b.y + b.height / 2];');
    const mouse = (type, x, y) => send('Input.dispatchMouseEvent', { type: type, x: x, y: y, button: 'left', clickCount: 1 });
    await mouse('mouseMoved', box[0], box[1]);
    await mouse('mousePressed', box[0], box[1]);
    await mouse('mouseReleased', box[0], box[1]);
    await page('window.__overture.menu.setState(' + S(withB) + '); return true;');
    await away(send);
    return page(TICK + 'const b = ' + row('backgrounds/b.png') + '; ' +
      'return [seen(b.querySelector(".check")), seen(b.querySelector(".tools"))];');
  }, [true, false]],
  ['Tab onto a row shows its rename and delete buttons', async (page, send) => {
    await page('R.querySelector(\x27[data-focus="row:background:"]\x27).focus(); return true;');
    await press(send, 'Tab', 9);
    return page('const a = R.activeElement; return [a && a.getAttribute("data-focus"), ' +
      'seen(a.closest(".row").querySelector(".tools"))];');
  }, ['row:background:backgrounds/a.png', true]],
  ['a mouse click after the keyboard drops the focus ring', async (page, send) => {
    await page(row('backgrounds/a.png') + '.focus(); return true;');
    const box = await page('const b = ' + row('backgrounds/a.png') + '.getBoundingClientRect(); return [b.x + 30, b.y + b.height / 2];');
    const ring = await page('return R.activeElement.matches(":focus-visible");');
    await clickAt(send, box[0], box[1]);
    await away(send);
    const after = await page(TICK + 'return [Boolean(R.activeElement && R.activeElement.matches(":focus-visible")), ' +
      'seen(' + row('backgrounds/a.png') + '.querySelector(".tools"))];');
    return [ring].concat(after);
  }, [true, false, false]],
  ['Tab again reaches the rename button', async (page, send) => {
    await page('R.querySelector(\'[data-focus="row:background:"]\').focus(); return true;');
    await press(send, 'Tab', 9);
    await press(send, 'Tab', 9);
    return page('const a = R.activeElement; return a && a.getAttribute("data-focus");');
  }, 'rename:background:backgrounds/a.png'],
  ['clicking a row sends the selection', 'window.__overture.menu.setState(' + S(state) + '); ' +
    'const r = ' + row('backgrounds/b.png') + '; r.focus(); r.click(); ' +
    'return window.sent.some(m => m.type === "select-background" && m.id === "backgrounds/b.png");', true],
  ['a host state keeps the focus and shows its notice', 'window.__overture.menu.setState(' +
    S(Object.assign({}, state, { message: '已导入' })) + '); ' +
    'const a = R.activeElement; const t = R.querySelector(".toast"); ' +
    'return [a && a.getAttribute("data-focus"), t.textContent, t.classList.contains("show")];',
    ['row:background:backgrounds/b.png', '已导入', true]],
  // b, not the selected a: Enter on a selected row selects nothing anyway.
  ['删除 moves the focus to 确认删除', row('backgrounds/b.png') + '.querySelector(".tool.danger").click(); ' + focusKey,
    'confirm:background:backgrounds/b.png'],
  ['a double click or a repeated Enter on 确认删除 deletes once, selects nothing',
    'const mark = window.sent.length; const c = R.querySelector(".confirm"); c.click(); c.click(); ' +
    'R.activeElement.dispatchEvent(new KeyboardEvent("keydown", { key: "Enter", bubbles: true })); ' +
    'const later = window.sent.slice(mark); ' +
    'return [later.filter(m => m.type === "delete-background").length, later.some(m => m.type === "select-background")];',
    [1, false]],
  ['a rename keeps its text across a host state', 'window.__overture.menu.setState(' + S(withB) + '); ' +
    row('backgrounds/a.png') + '.querySelector(".tool:not(.danger)").click(); ' + TICK +
    'const i = R.querySelector(".rename"); i.value = "zz"; i.dispatchEvent(new Event("input")); ' +
    'window.__overture.menu.setState(' + S(withB) + '); ' + TICK +
    'const j = R.querySelector(".rename"); return [j && j.value, R.activeElement === j];', ['zz', true]],
  ['Escape ends the rename on its row', 'R.querySelector(".rename").dispatchEvent(new KeyboardEvent("keydown", ' +
    '{ key: "Escape", bubbles: true })); ' + focusKey, 'row:background:backgrounds/a.png'],
  // Chromium sends no click when the pressed element is replaced before the release, so the
  // pressed row must still be in the page then.
  ['clicking another row mid-rename saves and selects', 'window.__overture.menu.setState(' + S(state) + '); ' +
    'const mark = window.sent.length; ' +
    row('backgrounds/a.png') + '.querySelector(".tool:not(.danger)").click(); ' +
    TICK + 'const i = R.querySelector(".rename"); i.focus(); i.value = "a2"; i.dispatchEvent(new Event("input")); ' +
    'const b = ' + row('backgrounds/b.png') + '; const at = { bubbles: true, composed: true, pointerId: 1, button: 0 }; ' +
    'b.dispatchEvent(new PointerEvent("pointerdown", at)); b.focus(); document.dispatchEvent(new PointerEvent("pointerup", at)); ' +
    'if (!b.isConnected) return "the pressed row was replaced"; b.click(); ' + TICK +
    'const later = window.sent.slice(mark); ' +
    'const renamed = later.some(m => m.type === "rename-background" && m.name === "a2"); ' +
    'const chosen = later.filter(m => m.type === "select-background").pop(); ' +
    'return [renamed, chosen && chosen.id];', [true, 'backgrounds/b.png']],
  ['dragging a row sends the new order', 'const rows = [...R.querySelectorAll(".page[data-tab=background] .row[data-id]")]; ' +
    'const box = rows[1].getBoundingClientRect(); ' +
    'const at = y => ({ bubbles: true, composed: true, pointerId: 1, button: 0, clientX: box.x + 20, clientY: box.y + 5 + y }); ' +
    'rows[1].dispatchEvent(new PointerEvent("pointerdown", at(0))); ' +
    'for (const y of [3, 8, -10, -25, -40]) document.dispatchEvent(new PointerEvent("pointermove", at(y))); ' + TICK +
    'document.dispatchEvent(new PointerEvent("pointerup", at(-40))); ' + TICK +
    'const sent = window.sent.filter(m => m.type === "reorder").pop(); return sent && sent.ids.join(" ");',
    'backgrounds/b.png backgrounds/a.png'],
  ['a drag survives the list changing under it', 'window.__overture.menu.setState(' + S(Object.assign({}, state, {
    backgrounds: state.backgrounds.concat([{ id: 'backgrounds/c.png', name: 'c', video: false, strength: 0.5 }]) })) + '); ' +
    'const rows = [...R.querySelectorAll(".page[data-tab=background] .row[data-id]")]; ' +
    'const box = rows[2].getBoundingClientRect(), top = rows[0].getBoundingClientRect(); ' +
    'const at = y => ({ bubbles: true, composed: true, pointerId: 1, button: 0, clientX: box.x + 20, clientY: y }); ' +
    'rows[2].dispatchEvent(new PointerEvent("pointerdown", at(box.y + 5))); ' +
    'for (let y = box.y + 5; y > top.y - 10; y -= 6) document.dispatchEvent(new PointerEvent("pointermove", at(y))); ' +
    // a deleted while the row is held
    'window.__overture.menu.setState(' + S(Object.assign({}, state, {
      backgrounds: [state.backgrounds[1], { id: 'backgrounds/c.png', name: 'c', video: false, strength: 0.5 }] })) + '); ' +
    'document.dispatchEvent(new PointerEvent("pointerup", at(top.y - 10))); ' + TICK +
    'const sent = window.sent.filter(m => m.type === "reorder").pop(); ' +
    'return [sent && sent.ids.join(" "), R.querySelectorAll(".page[data-tab=background] .row[data-id]").length];',
    ['backgrounds/c.png backgrounds/b.png', 2]],
  ['with 无 the loop start cannot be typed in', 'R.querySelector(\'[data-focus="segment:intro"]\').click(); ' +
    'return R.querySelector(".frame-input").disabled;', true],
  // Real typing, so the caret position counts: a rebuild mid-typing must not lose or reorder it.
  ['a loop frame typed across a host state', async (page, send) => {
    const withIntro = S(Object.assign({}, state, { intro: 'intros/x.mp4', intros: [Object.assign({}, state.intros[0], { frames: 500 })] }));
    await page('window.__overture.menu.setState(' + withIntro + '); R.querySelector(".frame-input").focus(); return true;');
    await send('Input.insertText', { text: '12' });
    await page('window.__overture.menu.setState(' + withIntro + '); return true;');
    await send('Input.insertText', { text: '0' });
    return page('await new Promise(r => setTimeout(r, 400)); const saved = window.sent.filter(m => m.type === "loop").pop(); ' +
      'return [R.querySelector(".frame-input").value, saved && saved.frame];');
  }, ['120', 120]],
  // The slider moved with an arrow key: no pointer release or mouse leave closes the frame then.
  ['the loop frame preview closes when the tab changes', async (page, send) => {
    await page('R.querySelector(\'[data-focus="loop-range"]\').focus(); return true;');
    await press(send, 'ArrowRight', 39);
    return page(TICK + 'const shown = R.querySelector(".preview.frame").classList.contains("show"); ' +
      'R.querySelector(\'[data-focus="segment:background"]\').click(); ' + TICK +
      'return [shown, R.querySelector(".preview.frame").classList.contains("show")];');
  }, [true, false]],
  ['with 无 the layout and strength cannot be changed', 'window.__overture.menu.setState(' +
    S(Object.assign({}, state, { background: null })) + '); ' +
    'return [R.querySelector(\'[data-focus="strength"]\').disabled, ' +
    '[...R.querySelectorAll(\'[data-focus^="segment:card"],[data-focus^="segment:window"]\')].every(b => b.disabled)];', [true, true]],
  ['Enter on a rename keeps the focus on the renamed row', async (page, send) => {
    await page('window.__overture.menu.setState(' + S(state) + '); ' + row('backgrounds/b.png') +
      '.querySelector(".tool:not(.danger)").click(); return true;');
    await page(TICK + 'const i = R.querySelector(".rename"); i.focus(); i.select(); return true;');
    await send('Input.insertText', { text: 'b2' });
    await press(send, 'Enter', 13);
    const renamed = Object.assign({}, state, { backgrounds: [state.backgrounds[0], { id: 'backgrounds/b2.png', name: 'b2', video: false, strength: 0.5 }] });
    return page('window.__overture.menu.setState(' + S(renamed) + '); ' + TICK + focusKey);
  }, 'row:background:backgrounds/b2.png'],
  // As in Codex, 皮肤 sits low in the rail, so the panel opens upward and grows toward the notice.
  ['a notice moves with the panel when the list grows', 'const aside = document.querySelector("aside"); ' +
    'aside.style.paddingTop = Math.round(innerHeight * 0.75) + "px"; ' +
    TRIGGER + '.click(); await new Promise(r => setTimeout(r, 250)); ' + TRIGGER + '.click(); ' + TICK +
    'window.__overture.menu.setState(' + S(Object.assign({}, state, { message: '已删除' })) + '); ' + TICK +
    'const before = R.querySelector(".panel").getBoundingClientRect().top; ' +
    'window.__overture.menu.setState(' + S(Object.assign({}, state, { backgrounds: state.backgrounds.concat([
      { id: 'backgrounds/c.png', name: 'c', video: false, strength: 0.5 }, { id: 'backgrounds/d.png', name: 'd', video: false, strength: 0.5 }]) })) + '); ' + TICK +
    'const t = R.querySelector(".toast").getBoundingClientRect(), p = R.querySelector(".panel").getBoundingClientRect(); ' +
    'aside.style.paddingTop = ""; ' +
    'return [p.top < before, R.querySelector(".toast").classList.contains("show"), t.bottom <= p.top];', [true, true, true]],
  ['Escape closes the menu', 'R.querySelector(".panel").dispatchEvent(new KeyboardEvent("keydown", ' +
    '{ key: "Escape", bubbles: true })); await new Promise(r => setTimeout(r, 250)); return R.querySelector(".panel").hidden;', true],
  ['Escape right after a mouse open closes it', async (page, send) => {
    const box = await page('const b = ' + TRIGGER + '.getBoundingClientRect(); return [b.x + b.width / 2, b.y + b.height / 2];');
    await clickAt(send, box[0], box[1]);
    const opened = await page(TICK + 'return !R.querySelector(".panel").hidden;');
    await press(send, 'Escape', 27);
    return [opened, await page('await new Promise(r => setTimeout(r, 250)); return R.querySelector(".panel").hidden;')];
  }, [true, true]],
  ['Escape still closes after a press on a blank part of the menu', async (page, send) => {
    const box = await page(TRIGGER + '.click(); ' + TICK + 'window.__overture.menu.setState(' + S(state) + '); ' +
      'R.querySelector(\'[data-focus="segment:background"]\').click(); ' +
      'const b = R.querySelector(".control .label").getBoundingClientRect(); return [b.x + 5, b.y + b.height / 2];');
    await clickAt(send, box[0], box[1]);
    await press(send, 'Escape', 27);
    return page('await new Promise(r => setTimeout(r, 250)); return R.querySelector(".panel").hidden;');
  }, true],
  ['closing the menu disarms 确认删除', TRIGGER + '.click(); ' + TICK + row('backgrounds/b.png') + '.querySelector(".tool.danger").click(); ' +
    'const armed = Boolean(R.querySelector(".confirm")); ' + TRIGGER + '.click(); await new Promise(r => setTimeout(r, 250)); ' +
    TRIGGER + '.click(); ' + TICK + 'return [armed, Boolean(R.querySelector(".confirm"))];', [true, false]],
  ['a reply that lands while the menu closes shows no notice', TRIGGER + '.click(); ' + TICK +
    'window.__overture.menu.setState(' + S(Object.assign({}, state, { message: '已改名为「b2」。' })) + '); ' +
    'await new Promise(r => setTimeout(r, 300)); return R.querySelector(".toast").classList.contains("show");', false],
  // From here on, real key presses (keyDown with its character, as Chromium needs for buttons).
  ['a mouse click on 皮肤 after a key press drops the keyboard ring', async (page, send) => {
    const T = TRIGGER;
    await page(T + '.focus(); return true;');
    await press(send, 'ArrowRight', 39);
    const ringBefore = await page('return ' + T + '.matches(":focus-visible");');
    const box = await page('const b = ' + T + '.getBoundingClientRect(); return [b.x + b.width / 2, b.y + b.height / 2];');
    await clickAt(send, box[0], box[1]);
    const after = await page(TICK + 'return [!R.querySelector(".panel").hidden, ' + T + '.matches(":focus-visible")];');
    return [ringBefore].concat(after);
  }, [true, true, false]],
  ['Enter in the loop field keeps the focus; Escape then closes the menu', async (page, send) => {
    const withIntro = S(Object.assign({}, state, { intro: 'intros/x.mp4' }));
    await page('window.__overture.menu.setState(' + withIntro + '); R.querySelector(\'[data-focus="segment:intro"]\').click(); ' +
      'R.querySelector(".frame-input").focus(); return true;');
    await send('Input.insertText', { text: '7' });
    await press(send, 'Enter', 13);
    const kept = await page('const a = R.activeElement; return a && a.getAttribute("data-focus");');
    await press(send, 'Escape', 27);
    return [kept, await page('await new Promise(r => setTimeout(r, 250)); return R.querySelector(".panel").hidden;')];
  }, ['loop-number', true]],
  ['an expired 确认删除 hands the keyboard focus back to 删除', async (page, send) => {
    await page(TRIGGER + '.click(); window.__overture.menu.setState(' + S(state) + '); ' +
      'R.querySelector(\'[data-focus="segment:background"]\').click(); ' +
      row('backgrounds/b.png') + '.querySelector(".tool.danger").focus(); return true;');
    await press(send, 'Enter', 13);
    const asked = await page(focusKey);
    return [asked, await page('await new Promise(r => setTimeout(r, 4600)); ' + focusKey)];
  }, ['confirm:background:backgrounds/b.png', 'delete:background:backgrounds/b.png']],
  // A real video for the frame preview: the sample clip, turned into a blob URL as the host does.
  ['coming back to an intro whose video loaded shows its frame, not 「载入中」', async (page, send) => {
    const video = 'data:video/mp4;base64,' + fs.readFileSync(path.join(__dirname, 'fixtures', 'sample.mp4')).toString('base64');
    const two = S(Object.assign({}, state, { intro: 'intros/x.mp4',
      intros: [Object.assign({}, state.intros[0], { frames: 144, end: 4.8, loop: 10 }), { id: 'intros/z.mp4', name: 'z', video: true, frames: 144, end: 4.8, loop: 5 }] }));
    await page('if (R.querySelector(".panel").hidden) ' + TRIGGER + '.click(); ' + TICK + 'window.__overture.menu.setState(' + two + '); ' +
      'R.querySelector(\'[data-focus="segment:intro"]\').click(); R.querySelector(".frame-input").focus(); return true;');
    // x's video arrives and loads.
    await page('const b = await (await fetch(' + S(video) + ')).blob(); window.__overturePreviewVideoUrl = URL.createObjectURL(b); ' +
      'window.__overture.menu.setVideo("intros/x.mp4"); await new Promise(r => setTimeout(r, 800)); return true;');
    const first = await page('return R.querySelector(".preview.frame").classList.contains("loaded");');
    // Switch to z, whose video never comes, then back to x.
    await page('window.__overture.menu.setState(' + two.replace('"intro":"intros/x.mp4"', '"intro":"intros/z.mp4"') + '); ' + TICK +
      'R.querySelector(".frame-input").focus(); ' + TICK + 'R.querySelector(".frame-input").blur(); return true;');
    await page('window.__overture.menu.setState(' + two + '); ' + TICK + 'R.querySelector(".frame-input").focus(); return true;');
    return [first, await page(TICK + 'const f = R.querySelector(".preview.frame"); return f.classList.contains("show") && f.classList.contains("loaded");')];
  }, [true, true]],
  ['the hover preview and the frame preview never show together', async (page, send) => {
    const withIntro = S(Object.assign({}, state, { intro: 'intros/x.mp4',
      intros: [Object.assign({}, state.intros[0], { loop: 10 }), { id: 'intros/y.mp4', name: 'y', video: true, frames: 50, end: 2, loop: 0 }] }));
    await page('if (R.querySelector(".panel").hidden) ' + TRIGGER + '.click(); ' + TICK + 'window.__overture.menu.setState(' + withIntro + '); ' +
      'R.querySelector(\'[data-focus="segment:intro"]\').click(); R.querySelector(".frame-input").focus(); return true;');
    const frameShown = await page(TICK + 'return R.querySelector(".preview.frame").classList.contains("show");');
    const box = await page('const b = R.querySelector(\'.page[data-tab="intro"] .row[data-id="intros/y.mp4"]\').getBoundingClientRect(); ' +
      'return [b.x + 30, b.y + b.height / 2];');
    await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: box[0], y: box[1] });
    // No thumbnail comes from a host here, so the hover bubble is given one.
    await page('await new Promise(r => setTimeout(r, 250)); window.__overture.menu.setPreview("intros/y.mp4", ' +
      '"data:image/gif;base64,R0lGODlhAQABAAAAACw="); return true;');
    const after = await page('await new Promise(r => setTimeout(r, 200)); return [R.querySelector(".preview:not(.frame)").classList.contains("show"), ' +
      'R.querySelector(".preview.frame").classList.contains("show")];');
    // And the other way: typing a frame while the hover preview shows.
    await page('R.querySelector(".frame-input").focus(); return true;');
    await send('Input.insertText', { text: '3' });
    const typed = await page('await new Promise(r => setTimeout(r, 100)); return [R.querySelector(".preview:not(.frame)").classList.contains("show"), ' +
      'R.querySelector(".preview.frame").classList.contains("show")];');
    return [frameShown].concat(after, typed);
  }, [true, true, false, false, true]],
  ['皮肤 docks in the rail above the gear', 'const host = [...document.querySelectorAll("*")].find(e => e.shadowRoot && e.shadowRoot.querySelector(".trigger")); ' +
    'return [host.parentElement.className, host.nextElementSibling && host.nextElementSibling.querySelector("button").getAttribute("aria-label"), ' +
    'host.classList.contains("floating")];', ['flex-col', '打开个人资料菜单', false]],
  ['Shift+Tab from the first control goes back to 皮肤, menu open', async (page, send) => {
    await page('if (R.querySelector(".panel").hidden) ' + TRIGGER + '.click(); ' + TICK +
      'R.querySelector(\'[data-focus="segment:background"]\').focus(); return true;');
    await press(send, 'Tab', 9, 8);
    return page(TICK + 'const t = ' + TRIGGER + '; return [' + OPEN + ', t.getRootNode().activeElement === t];');
  }, [true, true]],
  ['Tab from 皮肤 after a mouse open goes into the menu', async (page, send) => {
    await page('if (!R.querySelector(".panel").hidden) ' + TRIGGER + '.click(); await new Promise(r => setTimeout(r, 250)); ' +
      'window.__overture.menu.setState(' + S(state) + '); return true;');
    const box = await page('const b = ' + TRIGGER + '.getBoundingClientRect(); return [b.x + b.width / 2, b.y + b.height / 2];');
    await clickAt(send, box[0], box[1]);
    await press(send, 'Tab', 9);
    // The intro tab is still the one shown, with 无 selected there.
    return page(TICK + 'const a = R.activeElement; return [' + OPEN + ', a ? a.getAttribute("data-focus") : "outside the menu"];');
  }, [true, 'row:intro:']],
  ['the 皮肤 tooltip goes when the keyboard opens the menu under the resting mouse', async (page, send) => {
    await page('if (!R.querySelector(".panel").hidden) ' + TRIGGER + '.click(); await new Promise(r => setTimeout(r, 250)); return true;');
    const box = await page('const b = ' + TRIGGER + '.getBoundingClientRect(); return [b.x + b.width / 2, b.y + b.height / 2];');
    // From elsewhere: the step before left the mouse on 皮肤.
    await away(send);
    await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: box[0], y: box[1] });
    const shown = await page('await new Promise(r => setTimeout(r, 300)); return R.querySelector(".hint").classList.contains("show");');
    await page(TRIGGER + '.focus(); return true;');
    await press(send, 'Enter', 13);
    const after = await page(TICK + 'return [' + OPEN + ', R.querySelector(".hint").classList.contains("show")];');
    await away(send);
    return [shown].concat(after);
  }, [true, true, false]],
  ['Shift+Tab from 皮肤 back into Codex closes the menu', async (page, send) => {
    await page('if (R.querySelector(".panel").hidden) ' + TRIGGER + '.click(); ' + TICK + TRIGGER + '.focus(); return true;');
    await press(send, 'Tab', 9, 8);
    return page('await new Promise(r => setTimeout(r, 250)); return R.querySelector(".panel").hidden;');
  }, true],
  ['Escape in a rename cancels it and leaves the menu open', async (page, send) => {
    await page('if (R.querySelector(".panel").hidden) ' + TRIGGER + '.click(); ' + TICK + 'window.__overture.menu.setState(' + S(state) + '); ' +
      'R.querySelector(\'[data-focus="segment:background"]\').click(); window.sent = []; return true;');
    // Opened with the mouse, as a user would.
    await page('const b = ' + row('backgrounds/b.png') + '.getBoundingClientRect(); return true;');
    const box = await page('const t = ' + row('backgrounds/b.png') + '.querySelector(".tool:not(.danger)"); ' +
      row('backgrounds/b.png') + '.dispatchEvent(new MouseEvent("mouseover", { bubbles: true })); const b = ' + row('backgrounds/b.png') +
      '.getBoundingClientRect(); return [b.right - 40, b.y + b.height / 2];');
    await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: box[0], y: box[1] });
    const pencil = await page(TICK + 'const b = ' + row('backgrounds/b.png') + '.querySelector(".tool:not(.danger)").getBoundingClientRect(); ' +
      'return [b.x + b.width / 2, b.y + b.height / 2];');
    await clickAt(send, pencil[0], pencil[1]);
    const editing = await page(TICK + 'return Boolean(R.querySelector(".rename")) && R.activeElement === R.querySelector(".rename");');
    await send('Input.insertText', { text: 'zz' });
    await press(send, 'Escape', 27);
    return [editing].concat(await page('await new Promise(r => setTimeout(r, 250)); ' +
      'return [R.querySelector(".panel").hidden, Boolean(R.querySelector(".rename")), window.sent.some(m => m.type === "rename-background")];'));
  }, [true, false, false, false]],
  ['Escape during a drag cancels it; the next Escape closes the menu', async (page, send) => {
    await page('if (R.querySelector(".panel").hidden) ' + TRIGGER + '.click(); ' + TICK + 'window.__overture.menu.setState(' + S(state) + '); ' +
      'R.querySelector(\'[data-focus="segment:background"]\').click(); window.sent = []; return true;');
    const box = await page('const b = ' + row('backgrounds/a.png') + '.getBoundingClientRect(); return [b.x + 30, b.y + b.height / 2];');
    const mouse = (type, y) => send('Input.dispatchMouseEvent', { type: type, x: box[0], y: y, button: 'left', clickCount: 1 });
    await mouse('mouseMoved', box[1]);
    await mouse('mousePressed', box[1]);
    await mouse('mouseMoved', box[1] + 20);
    await press(send, 'Escape', 27);
    await mouse('mouseReleased', box[1] + 20);
    const kept = await page('await new Promise(r => setTimeout(r, 250)); return [!R.querySelector(".panel").hidden, window.sent.some(m => m.type === "reorder")];');
    await press(send, 'Escape', 27);
    return kept.concat(await page('await new Promise(r => setTimeout(r, 250)); return R.querySelector(".panel").hidden;'));
  }, [true, false, true]],
  ['Tab in a rename saves it and keeps the focus in the menu', async (page, send) => {
    await page('if (R.querySelector(".panel").hidden) ' + TRIGGER + '.click(); ' + TICK + 'window.__overture.menu.setState(' + S(state) + '); ' +
      'R.querySelector(\'[data-focus="segment:background"]\').click(); window.sent = []; ' + row('backgrounds/b.png') +
      '.querySelector(".tool:not(.danger)").click(); return true;');
    await page(TICK + 'const i = R.querySelector(".rename"); i.focus(); i.select(); return true;');
    await send('Input.insertText', { text: 'b3' });
    await press(send, 'Tab', 9);
    const after = await page(TICK + 'const r = window.sent.filter(m => m.type === "rename-background").pop(); ' +
      'return [r ? r.name : null, R.activeElement ? R.activeElement.getAttribute("data-focus") : "outside the menu"];');
    await press(send, 'Escape', 27);
    return after.concat(await page('await new Promise(r => setTimeout(r, 250)); return R.querySelector(".panel").hidden;'));
  }, ['b3', 'row:background:backgrounds/b.png', true]],
  // The last control of each page: the strength slider, and the loop start's frame field.
  ['Tab past the last control closes the menu', async (page, send) => {
    const withIntro = S(Object.assign({}, state, { intro: 'intros/x.mp4' }));
    const closed = [];
    for (const [tab, last] of [['background', 'strength'], ['intro', 'loop-number']]) {
      await page('if (R.querySelector(".panel").hidden) ' + TRIGGER + '.click(); ' + TICK + 'window.__overture.menu.setState(' + withIntro + '); ' +
        'R.querySelector(\'[data-focus="segment:' + tab + '"]\').click(); R.querySelector(\'[data-focus="' + last + '"]\').focus(); return true;');
      await press(send, 'Tab', 9);
      closed.push(await page('await new Promise(r => setTimeout(r, 250)); return R.querySelector(".panel").hidden;'));
    }
    return closed;
  }, [true, true]],
  ['dragging a keyboard-focused slider with the mouse drops its ring', async (page, send) => {
    await page(TRIGGER + '.click(); ' + TICK + 'window.__overture.menu.setState(' + S(state) + '); ' +
      'R.querySelector(\'[data-focus="segment:background"]\').click(); return true;');
    await press(send, 'Tab', 9);
    const before = await page('const s = R.querySelector(\'[data-focus="strength"]\'); s.focus(); return s.matches(":focus-visible");');
    const box = await page('const b = R.querySelector(\'[data-focus="strength"]\').getBoundingClientRect(); return [b.x + b.width / 2, b.y + b.height / 2];');
    const mouse = (type, x) => send('Input.dispatchMouseEvent', { type: type, x: x, y: box[1], button: 'left', clickCount: 1 });
    await mouse('mousePressed', box[0]);
    await mouse('mouseMoved', box[0] + 20);
    await mouse('mouseReleased', box[0] + 20);
    await away(send);
    return [before, await page(TICK + 'return R.querySelector(\'[data-focus="strength"]\').matches(":focus-visible");')];
  }, [true, false]],
  ['the frame preview goes when the mouse leaves the loop control', async (page, send) => {
    const withIntro = S(Object.assign({}, state, { intro: 'intros/x.mp4', intros: [Object.assign({}, state.intros[0], { loop: 10 })] }));
    await page('if (R.querySelector(".panel").hidden) ' + TRIGGER + '.click(); ' + TICK + 'window.__overture.menu.setState(' + withIntro + '); ' +
      'R.querySelector(\'[data-focus="segment:intro"]\').click(); R.querySelector(\'[data-focus="segment:intro"]\').blur(); return true;');
    const box = await page('const b = R.querySelector(\'[data-focus="loop-range"]\').getBoundingClientRect(); return [b.x + b.width / 2, b.y + b.height / 2];');
    await away(send);
    await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: box[0], y: box[1] });
    const shown = await page(TICK + 'return R.querySelector(".preview.frame").classList.contains("show");');
    // A drag released over the control: the frame stays while the mouse is still on it.
    const mouse = (type, x) => send('Input.dispatchMouseEvent', { type: type, x: x, y: box[1], button: 'left', clickCount: 1 });
    await mouse('mousePressed', box[0]);
    await mouse('mouseMoved', box[0] + 10);
    await mouse('mouseReleased', box[0] + 10);
    const kept = await page(TICK + 'return R.querySelector(".preview.frame").classList.contains("show");');
    await away(send);
    return [shown, kept, await page(TICK + 'return R.querySelector(".preview.frame").classList.contains("show");')];
  }, [true, true, false]],
  // The hover clip is only in the page while it plays; a detached one still gets its styles.
  ['a preview video is capped like a thumbnail', 'const v = document.createElement("video"); v.className = "clip solo"; ' +
    'R.querySelector(".preview:not(.frame)").appendChild(v); const c = getComputedStyle(v); const r = [c.maxWidth, c.maxHeight]; v.remove(); ' +
    'return r;', ['240px', '200px']]
];

// A real key press: keyDown with its character, as Chromium needs for buttons. modifiers 8 is Shift.
async function press(send, key, code, modifiers) {
  const text = key === 'Enter' ? String.fromCharCode(13) : undefined;
  await send('Input.dispatchKeyEvent', { type: 'keyDown', key: key, code: key, windowsVirtualKeyCode: code, text: text, modifiers: modifiers || 0 });
  await send('Input.dispatchKeyEvent', { type: 'keyUp', key: key, code: key, windowsVirtualKeyCode: code, modifiers: modifiers || 0 });
}

// The mouse moved off the menu, to an empty part of the page.
function away(send) {
  return send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: 600, y: 20 });
}

async function clickAt(send, x, y) {
  await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: x, y: y });
  await send('Input.dispatchMouseEvent', { type: 'mousePressed', x: x, y: y, button: 'left', clickCount: 1 });
  await send('Input.dispatchMouseEvent', { type: 'mouseReleased', x: x, y: y, button: 'left', clickCount: 1 });
}

(async () => {
  let list = [];
  for (let i = 0; i < 300 && !list.some(t => t.type === 'page'); i++) {
    try { list = await targets(); } catch (error) { list = []; }
    if (!list.some(t => t.type === 'page')) await sleep(100);
  }
  const target = list.find(t => t.type === 'page');
  if (!target) throw new Error('Edge showed no page in 30 seconds');
  const socket = new WebSocket(target.webSocketDebuggerUrl);
  const pending = {};
  const errors = [];
  let next = 0;
  socket.onmessage = event => {
    const message = JSON.parse(event.data);
    if (message.id && pending[message.id]) { pending[message.id](message); delete pending[message.id]; }
    if (message.method === 'Runtime.exceptionThrown') {
      const details = message.params.exceptionDetails;
      errors.push((details.exception && details.exception.description) || details.text);
    }
  };
  const send = (method, params) => new Promise(resolve => {
    const id = ++next;
    pending[id] = resolve;
    socket.send(JSON.stringify({ id: id, method: method, params: params }));
  });
  const run = async code => {
    const reply = await send('Runtime.evaluate', { expression: code, awaitPromise: true, returnByValue: true });
    if (reply.result.exceptionDetails) {
      const details = reply.result.exceptionDetails;
      throw new Error((details.exception && details.exception.description) || details.text);
    }
    return reply.result.result.value;
  };
  await new Promise((resolve, reject) => {
    socket.onopen = resolve;
    socket.onerror = () => reject(new Error('could not connect to Edge'));
  });
  socket.onclose = () => { if (!finishing) { console.log('FAIL menu smoke test: the connection to Edge closed'); finish(1); } };
  await send('Runtime.enable');
  // Headless Edge has no window focus; Codex's window does, and the rename relies on it.
  await send('Emulation.setFocusEmulationEnabled', { enabled: true });
  // Codex's rail as findAnchor knows it, with a control of Codex's after it, so 皮肤 docks in
  // the rail and tab order runs through Codex as it does there.
  await run('document.body.innerHTML = \'<aside class="app-shell-left-panel"><div class="flex-col">' +
    '<div><button aria-label="打开个人资料菜单">⚙</button></div></div></aside><main><button id="codex-last">x</button></main>\'; ' +
    'window.sent = []; window.__overtureHost = text => window.sent.push(JSON.parse(text)); ' +
    // As Codex does (seen in Codex 26.1120): Escape, seen first on window, blurs the focused element
    // and a moment later focuses Codex's composer. Codex leaves Escape in its own fields alone, but a
    // field in the menu's shadow root looks like the host to it.
    'window.addEventListener("keydown", e => { if (e.key !== "Escape" || /^(INPUT|TEXTAREA)$/.test(e.target.tagName)) return; ' +
    'let a = document.activeElement; while (a && a.shadowRoot && a.shadowRoot.activeElement) a = a.shadowRoot.activeElement; ' +
    'if (a && a.blur) a.blur(); setTimeout(() => document.getElementById("codex-last").focus(), 20); }, true); true');
  await run(script + '; true');
  await run('window.__overture.menu.setState(' + S(state) + '); true');

  let failed = 0;
  const page = code => run('(async () => { const R = ' + ROOT + '; ' + SEEN + code + ' })()');
  for (const [what, code, expected] of steps) {
    let actual;
    try { actual = typeof code === 'function' ? await code(page, send) : await page(code); }
    catch (error) { actual = 'threw ' + error.message.split('\n')[0]; }
    const ok = S(actual) === S(expected);
    if (!ok) failed++;
    console.log((ok ? 'PASS ' : 'FAIL ') + 'menu: ' + what + (ok ? '' : ' (got ' + S(actual) + ')'));
  }
  if (errors.length) {
    failed++;
    console.log('FAIL menu: errors in the page: ' + errors.map(e => e.split('\n')[0]).join(' | '));
  }
  finishing = true;
  socket.close();
  return failed;
})().then(failed => { finish(failed ? 1 : 0); }, error => { console.log('FAIL menu smoke test: ' + error.message); finish(1); });

function finish(code) {
  if (finish.called) return;
  finish.called = true;
  finishing = true;
  edge.kill();
  // Edge's helper processes may hold profile files for a moment after it is killed.
  setTimeout(() => {
    try { fs.rmSync(profile, { recursive: true, force: true, maxRetries: 10, retryDelay: 200 }); }
    catch (error) { console.log('note: could not remove ' + profile + ': ' + error.message); }
    process.exit(code);
  }, 500);
}
