(function (config) {
  // Intro inside the Codex page. The whole video stays visible and centred on black.
  // Codex Overture.exe calls play() after the first frame is on screen and its native cover
  // has faded.
  /* include seamless.js */
  var M = window.__overture = window.__overture || {};
  var BINDING = '__overtureHost';
  if (M.splash) M.splash.remove('replaced');
  var url = window.__overtureIntroUrl;
  if (!url) return { ok: false, reason: 'no-video' };

  function send(type, extra) {
    var payload = extra || {};
    payload.type = type;
    try { if (typeof window[BINDING] === 'function') window[BINDING](JSON.stringify(payload)); } catch (e) {}
  }

  var overlay = document.createElement('div');
  overlay.id = 'overture-splash';
  overlay.style.cssText = 'position:fixed;inset:0;z-index:2147483647;background:#000;overflow:hidden;opacity:1;' +
    'transition:opacity ' + config.fadeMs + 'ms ease;';
  var video = document.createElement('video');
  video.style.cssText = 'position:absolute;inset:0;width:100%;height:100%;object-fit:contain;';
  video.muted = true;
  video.playsInline = true;
  video.preload = 'auto';
  video.src = url;
  overlay.appendChild(video);

  var loopStart = typeof config.loopStart === 'number' && config.loopStart > 0 ? config.loopStart : null;
  // With a loop, a second copy waits on the loop start so the seam never seeks (seamless.js).
  var spare = null;
  var looper = null;
  if (loopStart !== null) {
    spare = document.createElement('video');
    spare.style.cssText = video.style.cssText;
    spare.muted = true;
    spare.playsInline = true;
    spare.preload = 'auto';
    spare.src = url;
    overlay.insertBefore(spare, video);
  }
  document.documentElement.appendChild(overlay);
  var phase = 'loading';
  var finishing = false;
  var waitingSince = 0;
  var done = false;
  var cap = 0;

  // Clicks and keys never reach Codex while the intro is up. Escape skips it; nothing on screen
  // says so.
  function block(event) {
    event.stopPropagation();
    event.preventDefault();
    if (event.type === 'keydown' && event.key === 'Escape' && !event.repeat && phase !== 'loading') fade('skipped');
  }
  var BLOCKED = ['keydown', 'keyup', 'keypress', 'pointerdown', 'mousedown', 'mouseup', 'click', 'wheel', 'contextmenu', 'drop'];
  BLOCKED.forEach(function (type) { window.addEventListener(type, block, { capture: true, passive: false }); });

  // An input method commits text without key events that can be cancelled, so nothing in the
  // page may hold the focus while the intro is up. Whatever Codex focused gets it back after.
  var refocus = null;
  function keepFocusOut(event) {
    var target = event.target;
    if (!target || target === document.body || target === document.documentElement || typeof target.blur !== 'function') return;
    refocus = target;
    target.blur();
  }
  if (document.activeElement) keepFocusOut({ target: document.activeElement });
  window.addEventListener('focusin', keepFocusOut, true);

  function composerReady() {
    var editor = document.querySelector('.ProseMirror[contenteditable="true"]');
    if (!editor) return false;
    var rect = editor.getBoundingClientRect();
    return rect.width > 0 && rect.height > 0;
  }

  function appReady() { return composerReady() && M.skinApplied === true; }

  var api = null;
  var check = 0;
  var failsafe = 0;

  function finish(reason) {
    if (done) return;
    done = true;
    clearInterval(check);
    clearTimeout(failsafe);
    clearTimeout(cap);
    BLOCKED.forEach(function (type) { window.removeEventListener(type, block, { capture: true }); });
    window.removeEventListener('focusin', keepFocusOut, true);
    if (refocus && refocus.isConnected) {
      try { refocus.focus({ preventScroll: true }); } catch (e) {}
    }
    if (looper) looper.stop();
    [video, spare].forEach(function (element) {
      if (!element) return;
      try { element.pause(); element.removeAttribute('src'); element.load(); } catch (e) {}
    });
    try { URL.revokeObjectURL(url); } catch (e) {}
    if (window.__overtureIntroUrl === url) window.__overtureIntroUrl = null;
    overlay.remove();
    if (M.splash === api) M.splash = null;
    send('splash-done', { reason: reason });
  }

  function fade(reason) {
    if (done || phase === 'fading') return;
    phase = 'fading';
    overlay.style.opacity = '0';
    setTimeout(function () { finish(reason); }, config.fadeMs);
  }

  // Waiting starts in the loop segment (or on the final frame without one). Once Codex
  // is ready the current pass plays to the end before fading.
  check = setInterval(function () {
    if (done || phase === 'fading') return;
    var waiting = phase === 'holding' || phase === 'looping' ||
      (phase === 'playing' && loopStart !== null && current().currentTime >= loopStart);
    if (!waiting) return;
    if (!waitingSince) waitingSince = Date.now();
    if (appReady()) {
      if (phase === 'holding') fade('ready');
      else finishing = true;
    } else if (Date.now() - waitingSince > config.readyTimeoutMs) {
      fade('ready-timeout');
    }
  }, 250);

  // The video on screen: with a loop, the two copies take turns.
  function current() { return looper ? looper.active() : video; }

  video.addEventListener('loadedmetadata', function () {
    if (loopStart !== null && !(loopStart < video.duration)) loopStart = null;
    if (loopStart === null) {
      if (spare) { spare.removeAttribute('src'); spare.load(); spare.remove(); spare = null; }
      return;
    }
    looper = seamlessLoop(video, spare, {
      loopStart: loopStart,
      end: config.videoEnd,
      // Once Codex is ready the current pass plays to the end and the intro fades.
      shouldLoop: function () { return !finishing && !done && phase !== 'fading'; },
      onSwap: function (from, to) {
        to.volume = from.volume;
        to.muted = from.muted;
        from.muted = true;
        if (phase === 'playing') phase = 'looping';
      },
      onEnd: function () { if (!done && phase !== 'fading') fade('ready'); }
    });
  });
  video.addEventListener('loadeddata', function () {
    if (phase !== 'loading') return;
    video.addEventListener('seeked', function () {
      requestAnimationFrame(function () {
        requestAnimationFrame(function () {
          if (phase !== 'loading') return;
          phase = 'ready';
          send('splash-ready');
        });
      });
    }, { once: true });
    video.currentTime = 0;
  });
  // Without a loop the last frame stays until Codex is ready; looping is seamless.js's.
  video.addEventListener('ended', function () {
    if (done || phase === 'fading' || looper) return;
    if (finishing) { fade('ready'); return; }
    phase = 'holding';
  });
  video.addEventListener('error', function () { finish('video-error'); });
  failsafe = setTimeout(function () { if (phase === 'loading') finish('load-timeout'); }, 15000);

  function play() {
    if (phase !== 'ready') return Promise.resolve('not-ready:' + phase);
    phase = 'playing';
    cap = setTimeout(function () { fade('overall-timeout'); },
      (video.duration || 0) * 1000 + config.readyTimeoutMs + 30000);
    video.muted = false;
    video.volume = 1;
    return video.play().then(function () { return 'sound'; }, function () {
      video.muted = true;
      return video.play().then(function () { return 'muted'; }, function () { finish('play-failed'); return 'failed'; });
    });
  }

  api = {
    play: play,
    remove: function (reason) { finish(reason || 'removed'); }
  };
  M.splash = api;
  return { ok: true };
})(__CONFIG__);
