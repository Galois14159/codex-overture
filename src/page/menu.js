(function (config) {
  // The 「皮肤」 button and menu inside Codex. Files stay with Codex Overture.exe: the
  // page renders the state it receives and sends requests through the CDP binding.
  // It looks like one of Codex's own dropdown menus.
  var M = window.__overture = window.__overture || {};
  var BINDING = '__overtureHost';
  // The gear at the bottom of the icon rail opens Codex's settings and profile menu.
  var ANCHOR_LABELS = ['打开个人资料菜单', 'Open profile menu'];
  var PANEL_WIDTH = 320;

  function codexIcon(body) {
    return '<svg width="16" height="16" viewBox="0 0 16 16" aria-hidden="true">' + body + '</svg>';
  }
  // Cropped to the ink so it spans about 16 px like the rail's other 20 px icons.
  var ICON = '<svg width="20" height="20" viewBox="1 1 18 18" fill="none" stroke="currentColor" ' +
    'stroke-width="1.25" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">' +
    '<path d="M10 2.75a7.25 7.25 0 1 0 0 14.5c1 0 1.5-.6 1.5-1.35 0-.4-.15-.7-.4-1-.25-.3-.4-.6-.4-1 0-.8.65-1.4 1.45-1.4h1.6a3.5 3.5 0 0 0 3.5-3.5c0-3.5-3.25-6.25-7.25-6.25Z"/>' +
    '<g fill="currentColor" stroke="none"><circle cx="6.5" cy="9" r="1.3"/><circle cx="9" cy="6" r="1.3"/><circle cx="12.6" cy="6.6" r="1.3"/></g></svg>';
  // Codex's own 16 px icons (photo, video, circle-slash, plus-sm, checkmark-md, pencil, trash),
  // taken from its app bundle so the menu matches the rest of Codex.
  var GLYPHS = {
    image: codexIcon('<path fill-rule="evenodd" clip-rule="evenodd" d="M10.0811 4.49854C11.1993 4.49854 12.1062 5.40572 12.1064 6.52393C12.1064 7.6423 11.1994 8.54932 10.0811 8.54932C8.96268 8.54932 8.05566 7.6423 8.05566 6.52393C8.05586 5.40572 8.9628 4.49854 10.0811 4.49854ZM10.0811 5.54932C9.5427 5.54932 9.10664 5.98562 9.10645 6.52393C9.10645 7.0624 9.54258 7.49854 10.0811 7.49854C10.6195 7.49854 11.0557 7.0624 11.0557 6.52393C11.0555 5.98562 10.6194 5.54932 10.0811 5.54932Z" fill="currentColor"/> <path fill-rule="evenodd" clip-rule="evenodd" d="M12 2.14111C13.3945 2.14111 14.5254 3.27198 14.5254 4.6665V11.3335C14.5252 12.7279 13.3944 13.8579 12 13.8579H4C2.60559 13.8579 1.47479 12.7279 1.47461 11.3335V4.6665C1.47461 3.27199 2.60548 2.14111 4 2.14111H12ZM2.52539 9.58447L3.55273 8.55811C3.94828 8.16258 4.46675 7.96473 4.98517 7.96473C5.50301 7.96473 6.0208 8.16214 6.41602 8.55713L10.6689 12.8081H12C12.8145 12.8081 13.4744 12.148 13.4746 11.3335V4.6665C13.4746 3.85188 12.8146 3.19189 12 3.19189H4C3.18538 3.19189 2.52539 3.85188 2.52539 4.6665V9.58447ZM4.9843 9.01484C4.73477 9.01484 4.48526 9.10998 4.29492 9.30029L2.52539 11.0698V11.3335C2.52557 12.148 3.18549 12.8081 4 12.8081H9.18359L5.67383 9.30029C5.48343 9.11 5.23386 9.01484 4.9843 9.01484Z" fill="currentColor"/>'),
    video: codexIcon('<path d="M8.66699 3.14111C10.0614 3.14129 11.1914 4.27209 11.1914 5.6665V5.98291L13.0693 4.60889C13.8124 4.06518 14.858 4.59544 14.8584 5.51611V10.4839C14.8584 11.4048 13.8125 11.9357 13.0693 11.3921L11.1914 10.0171V10.3335C11.1912 11.7278 10.0613 12.8577 8.66699 12.8579H4C2.60559 12.8579 1.47479 11.7279 1.47461 10.3335V5.6665C1.47461 4.27198 2.60548 3.14111 4 3.14111H8.66699ZM4 4.19189C3.18538 4.19189 2.52539 4.85188 2.52539 5.6665V10.3335C2.52557 11.148 3.18549 11.8081 4 11.8081H8.66699C9.48135 11.8079 10.1414 11.1479 10.1416 10.3335V5.6665C10.1416 4.85199 9.48146 4.19207 8.66699 4.19189H4ZM13.6895 5.45654L11.1914 7.28467V8.71533L13.6895 10.5444C13.7059 10.5565 13.7183 10.5595 13.7275 10.5601C13.7388 10.5607 13.7532 10.5585 13.7676 10.5513C13.782 10.5439 13.7927 10.5334 13.7988 10.5239C13.8038 10.5161 13.8086 10.5042 13.8086 10.4839V5.51611C13.8085 5.49623 13.8037 5.48476 13.7988 5.47705C13.7927 5.46757 13.782 5.45707 13.7676 5.44971C13.7532 5.44243 13.7388 5.44027 13.7275 5.44092C13.7183 5.44149 13.7059 5.44451 13.6895 5.45654Z" fill-rule="evenodd" clip-rule="evenodd" fill="currentColor"/>'),
    none: codexIcon('<path d="M1.29515 1.29527C1.50002 1.09039 1.83227 1.09069 2.03733 1.29527L14.7043 13.9623C14.909 14.1673 14.9092 14.4995 14.7043 14.7044C14.4994 14.9094 14.1672 14.9091 13.9621 14.7044L12.2258 12.9681C11.0874 13.9371 9.61264 14.5247 8.00022 14.5248C4.39656 14.5247 1.47483 11.603 1.47483 7.99937C1.47503 6.38698 2.06134 4.91112 3.0305 3.77281L1.29515 2.03746C1.09057 1.83239 1.09027 1.50014 1.29515 1.29527ZM3.77464 4.51695C2.99351 5.46341 2.5258 6.67668 2.52561 7.99937C2.52561 11.0231 4.97646 13.4749 8.00022 13.475C9.3231 13.4749 10.5361 13.0062 11.4826 12.225L3.77464 4.51695Z" fill-rule="evenodd" clip-rule="evenodd" fill="currentColor"/> <path d="M8.00022 1.47496C11.6037 1.47513 14.5256 4.3968 14.5256 8.00035C14.5256 8.68056 14.4144 9.33596 14.2102 9.94761C14.1184 10.2224 13.8209 10.371 13.5461 10.2796C13.2712 10.1878 13.1224 9.89054 13.2141 9.61558C13.3831 9.10944 13.4748 8.56595 13.4748 8.00035C13.4748 4.9767 11.0238 2.52591 8.00022 2.52574C7.43469 2.52574 6.89108 2.61749 6.38499 2.78648C6.11023 2.87811 5.81298 2.72998 5.72093 2.45542C5.62908 2.18041 5.77794 1.88223 6.05296 1.79039C6.66457 1.5862 7.32007 1.47496 8.00022 1.47496Z" fill="currentColor"/>'),
    plus: codexIcon('<path d="M8 3.80811C8.28984 3.80824 8.52539 4.04363 8.52539 4.3335V7.4751H11.666C11.956 7.4751 12.1914 7.71054 12.1914 8.00049C12.1911 8.29021 11.9558 8.52588 11.666 8.52588H8.52539V11.6665C8.52539 11.9564 8.28984 12.1918 8 12.1919C7.71005 12.1919 7.47461 11.9565 7.47461 11.6665V8.52588H4.33301C4.04322 8.52588 3.80788 8.29021 3.80762 8.00049C3.80762 7.71054 4.04306 7.4751 4.33301 7.4751H7.47461V4.3335C7.47461 4.04355 7.71005 3.80811 8 3.80811Z" fill="currentColor"/>'),
    check: codexIcon('<path d="M11.5624 4.0338C11.7255 3.79403 12.0522 3.73111 12.2919 3.89415C12.5314 4.05717 12.5933 4.38398 12.4306 4.62364L7.539 11.818C7.30083 12.1681 6.80219 12.215 6.50286 11.9156L3.62786 9.03478C3.4231 8.82953 3.42363 8.4964 3.62884 8.29161C3.8341 8.08683 4.16722 8.08733 4.372 8.29259L6.92474 10.8512L11.5624 4.0338Z" fill="currentColor"/>'),
    pencil: codexIcon('<path d="M9.41506 2.54535C10.5566 1.516 12.2884 1.57105 13.3399 2.64105C14.4597 3.72222 14.4959 5.5405 13.3467 6.68988L7.75588 12.2797C7.18583 12.8809 6.45561 13.2881 5.6924 13.4653H5.69045L2.59767 14.1762L2.5967 14.1743C2.4644 14.2058 2.19674 14.2328 1.98342 14.02C1.76937 13.8062 1.79632 13.5371 1.82814 13.4047L2.5381 10.3188C2.71723 9.5224 3.12639 8.8269 3.68752 8.26703L9.30568 2.64887L9.41506 2.54535ZM4.4297 9.01019C3.99658 9.44234 3.69398 9.96492 3.56252 10.5512L3.56154 10.5541L2.99513 13.0063L5.45607 12.4418C6.02206 12.3102 6.56957 12.0068 6.99513 11.558L7.00392 11.5483L11.5254 7.02582L8.96877 4.46918L4.4297 9.01019ZM12.5986 3.38422C11.9258 2.69135 10.7787 2.66298 10.0479 3.39203L10.0469 3.39105L9.71193 3.72602L12.2686 6.28266L12.6045 5.94769C13.3406 5.21146 13.3067 4.06829 12.6113 3.39691L12.5986 3.38422Z" fill-rule="evenodd" clip-rule="evenodd" fill="currentColor"/>'),
    trash: codexIcon('<path d="M6.66724 6.80762C6.95696 6.80788 7.19263 7.04322 7.19263 7.33301V10.6729C7.19256 10.9626 6.95692 11.197 6.66724 11.1973C6.37733 11.1973 6.14192 10.9627 6.14185 10.6729V7.33301C6.14185 7.04306 6.37729 6.80762 6.66724 6.80762Z" fill="currentColor"/> <path d="M9.33325 6.80762C9.6232 6.80762 9.85864 7.04306 9.85864 7.33301V10.6729C9.85857 10.9627 9.62316 11.1973 9.33325 11.1973C9.04335 11.1973 8.80793 10.9627 8.80786 10.6729V7.33301C8.80786 7.04306 9.0433 6.80762 9.33325 6.80762Z" fill="currentColor"/> <path d="M8.00024 1.25391C9.66003 1.25407 11.0236 2.52186 11.177 4.1416H13.6663C13.9562 4.1416 14.1917 4.37704 14.1917 4.66699C14.1914 4.95672 13.956 5.19238 13.6663 5.19238H13.1692L12.6995 12.1787C12.6105 13.5045 11.5096 14.5349 10.1809 14.5352H5.8313C4.50407 14.535 3.40273 13.5068 3.31177 12.1826L2.83228 5.19238H2.33325C2.04347 5.19238 1.80813 4.95672 1.80786 4.66699C1.80786 4.37704 2.0433 4.1416 2.33325 4.1416H4.82251C4.976 2.52175 6.34031 1.25391 8.00024 1.25391ZM4.35962 12.1104C4.41275 12.8838 5.05604 13.4842 5.8313 13.4844H10.1809C10.957 13.4841 11.6006 12.8828 11.6526 12.1084L12.1165 5.19238H3.88403L4.35962 12.1104ZM8.00024 2.30469C6.92101 2.30469 6.03114 3.10331 5.88306 4.1416H10.1174C9.96932 3.10342 9.07933 2.30485 8.00024 2.30469Z" fill-rule="evenodd" clip-rule="evenodd" fill="currentColor"/>')
  };

  // Codex's own theme variables (on <html>, so they reach into the shadow roots) give the
  // menu the look of Codex's dropdowns and follow its light and dark modes. The fallbacks
  // are the dark values measured on Codex 26.1120.
  var CSS =
    ':host{all:initial;display:block;font:inherit;' +
      '--fg:var(--color-token-foreground,#dfdfdf);--muted:var(--color-token-description-foreground,rgba(255,255,255,.5));' +
      '--surface:var(--color-surface-elevated-secondary,var(--color-token-dropdown-background,#2d2d2d));' +
      '--hover:var(--color-token-list-hover-background,rgba(255,255,255,.078));' +
      '--strong:var(--color-token-scrollbar-slider-hover-background,rgba(255,255,255,.156));' +
      '--line:var(--color-token-border,rgba(255,255,255,.084));--input:var(--color-token-input-border,rgba(255,255,255,.156));' +
      '--accent:var(--color-accent,#339cff);--focus:var(--color-token-focus-border,#0285ff);' +
      '--field-focus:color-mix(in srgb,var(--fg) 40%,transparent);' +
      '--danger:var(--color-text-danger-ghost,#e02e2a);--danger-hover:var(--color-background-danger-ghost-hover,rgba(250,66,62,.16));' +
      '--danger-solid:var(--color-background-danger-solid,#e02e2a);--danger-solid-hover:var(--color-background-danger-solid-hover,#ba2623);' +
      '--overlay:var(--shadow-dropdown-overlay,0 0 0 .5px rgba(255,255,255,.084),0 8px 16px -4px rgba(0,0,0,.12));' +
      'color:var(--fg);}' +

    // Trigger in the icon rail, like the rail's other buttons.
    '.trigger{all:unset;box-sizing:border-box;display:flex;align-items:center;justify-content:center;width:36px;height:36px;' +
      'border-radius:8px;cursor:pointer;font:inherit;font-size:14px;color:inherit;opacity:.5;transition:opacity .15s,background-color .15s;}' +
    '.trigger:hover,.trigger[aria-expanded="true"]{opacity:1;background:var(--hover);}' +
    '.trigger:focus-visible{opacity:1;box-shadow:0 0 0 1px var(--focus);}' +
    '.trigger .label{display:none;}' +
    ':host(.floating) .trigger .label{display:inline;margin-left:6px;}' +
    ':host(.floating) .trigger{width:auto;height:auto;padding:8px 14px;border-radius:999px;opacity:1;' +
      'background:color-mix(in srgb,var(--surface) 90%,transparent);backdrop-filter:blur(8px);box-shadow:var(--overlay);}' +
    // After the floating rule, which would otherwise win and hide the ring.
    ':host(.floating) .trigger:focus-visible{box-shadow:var(--overlay),0 0 0 1px var(--focus);}' +

    // The panel: Codex's dropdown surface, ring and shadow.
    '.panel:focus{outline:none;}' +
    '.panel{position:fixed;z-index:2147483000;width:' + PANEL_WIDTH + 'px;box-sizing:border-box;border-radius:16px;overflow:hidden;' +
      'color:var(--fg);font:inherit;font-size:13px;font-weight:430;line-height:1.43;' +
      'background:color-mix(in srgb,var(--surface) 90%,transparent);backdrop-filter:blur(8px);box-shadow:var(--overlay);' +
      'transform-origin:var(--origin,left bottom);}' +
    '.panel[hidden]{display:none;}' +
    '.panel.opening{animation:appear .14s ease-out;}' +
    '.panel.closing{animation:disappear .1s ease-in forwards;}' +
    '@keyframes appear{from{opacity:0;transform:scale(.97);}}' +
    '@keyframes disappear{to{opacity:0;transform:scale(.97);}}' +
    '.scroll{max-height:min(72vh,680px);overflow:auto;padding:4px;box-sizing:border-box;' +
      'scrollbar-width:thin;scrollbar-color:var(--strong) transparent;}' +

    // Tabs for 背景 and 开场动画. Both pages share one grid cell, so the panel keeps the
    // height of the taller one and does not jump when switching.
    '.tabs{display:flex;padding:6px 8px 2px;}' +
    '.tabs .segments button{padding:4px 16px;font-size:12.5px;}' +
    '.pages{display:grid;}' +
    '.page{grid-area:1/1;min-width:0;}' +
    '.page[aria-hidden="true"]{visibility:hidden;pointer-events:none;}' +
    '.row.add{color:var(--muted);}' +
    '.row.add:hover{color:var(--fg);}' +
    '.row.add .badge{color:inherit;}' +

    // Asset rows, sized like Codex's menu items. The selected row keeps the hover colour,
    // which slides along when the selection changes.
    '.list{position:relative;}' +
    // Dragging a row: the row's place stays empty, the others slide aside, a copy follows the pointer.
    '.list.dragging{user-select:none;}' +
    '.list.dragging .glow{opacity:0;transition:none;}' +
    '.list.dragging .row:hover{background:transparent;}' +
    '.list.dragging .tools{display:none !important;}' +
    '.list.dragging .row:hover .tools ~ .check{display:flex;}' +
    '.list.dragging .row.shifting{transition:transform .2s cubic-bezier(.2,0,0,1);}' +
    '.row.drag-source{opacity:0;}' +
    '.panel.dragging,.panel.dragging *{cursor:grabbing !important;}' +
    // .row.drag-ghost: the copy is a row too, and the .row rule further down would make it relative.
    '.row.drag-ghost{position:fixed;z-index:2147483002;margin:0;box-sizing:border-box;pointer-events:none;' +
      // It sits outside the panel, so it takes the panel's type explicitly.
      'color:var(--fg);font-size:13px;font-weight:430;line-height:1.43;' +
      // Codex's own drag overlay: border border-default bg-surface-secondary opacity-70 shadow-lg,
      // as wide as its content.
      'width:auto;border:1px solid var(--line);border-radius:10px;opacity:.7;' +
      'background:var(--color-surface-secondary,#1b1b1b);box-shadow:var(--shadow-lg,0 4px 8px -2px rgba(0,0,0,.1));}' +
    '.drag-ghost .tools,.drag-ghost .check{display:none !important;}' +
    '.glow{position:absolute;left:0;right:0;top:0;height:30px;border-radius:12px;pointer-events:none;background:var(--hover);' +
      'transition:transform .2s ease;}' +
    '.glow.still{transition:none;}' +
    '.row{position:relative;display:flex;align-items:center;gap:8px;height:30px;padding:0 6px 0 8px;border-radius:12px;cursor:pointer;outline:none;}' +
    '.row:not([data-selected="true"]):hover{background:var(--hover);}' +
    '.row:focus-visible{box-shadow:inset 0 0 0 1px var(--focus);}' +
    '.badge{flex:none;display:flex;color:var(--muted);}' +
    '.name{flex:1;min-width:0;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;}' +
    '.check{flex:none;display:flex;}' +
    // Collapsed rather than display:none, so Tab can still reach them: a button that is hidden
    // while the focus moves to it drops the focus out of the menu.
    // The negative margin takes back the row's gap, so a collapsed set leaves the name its room.
    '.tools{flex:none;display:flex;gap:2px;width:0;margin-left:-8px;overflow:hidden;opacity:0;}' +
    // Keyboard focus only (:focus-visible): a mouse click focuses the row too, and the selected
    // row would keep its tools instead of the check after the mouse left.
    '.row:hover .tools,.row:focus-visible .tools,.row:has(:focus-visible) .tools,.tools.confirming{width:auto;margin-left:0;overflow:visible;opacity:1;}' +
    // While the tools show, they take the check's place, so 删除 is always the last icon.
    '.row:hover .tools ~ .check,.row:focus-visible .tools ~ .check,.row:has(:focus-visible) .tools ~ .check,' +
      '.tools.confirming ~ .check{display:none;}' +
    '.tool{all:unset;box-sizing:border-box;display:flex;align-items:center;justify-content:center;width:22px;height:22px;border-radius:6px;' +
      'cursor:pointer;color:var(--muted);transition:background-color .15s,color .15s;}' +
    '.tool:hover{color:var(--fg);background:var(--strong);}' +
    // 删除 is red like Codex's own destructive items.
    '.tool.danger{color:var(--danger);}' +
    '.tool.danger:hover{color:var(--danger);background:var(--danger-hover);}' +
    // all:unset removed the browser's focus ring; keyboard users need to see where they are.
    '.tool:focus-visible,.confirm:focus-visible,.segments button:focus-visible{box-shadow:0 0 0 1px var(--focus);}' +
    '.confirm{all:unset;box-sizing:border-box;cursor:pointer;font-size:12px;color:#fff;padding:1px 8px;border-radius:6px;background:var(--danger-solid);}' +
    '.confirm:hover{background:var(--danger-solid-hover);}' +
    '.rename{flex:1;min-width:0;box-sizing:border-box;height:24px;font:inherit;color:inherit;padding:0 7px;outline:none;' +
      'border-radius:7px;background:transparent;border:1px solid var(--field-focus);}' +

    // Controls: a segmented switch and a slider with its value.
    '.control{display:flex;align-items:center;gap:10px;height:32px;padding:0 8px;}' +
    '.control > .label{flex:none;width:52px;font-size:12px;color:var(--muted);}' +
    '.control.disabled{opacity:.4;pointer-events:none;}' +
    // Both options as wide as the longer label, and no wider: the switch hugs its text.
    '.segments{position:relative;flex:none;display:inline-grid;grid-auto-flow:column;grid-auto-columns:1fr;padding:2px;' +
      'border-radius:9px;background:var(--hover);}' +
    '.thumb{position:absolute;top:2px;bottom:2px;left:2px;width:calc(50% - 2px);border-radius:7px;background:var(--strong);' +
      'transition:transform .2s ease;}' +
    '.segments[data-second="true"] .thumb{transform:translateX(100%);}' +
    '.segments button{all:unset;position:relative;text-align:center;cursor:pointer;font-size:12px;padding:3px 12px;white-space:nowrap;color:var(--muted);' +
      'transition:color .15s;}' +
    '.segments button[aria-pressed="true"]{color:var(--fg);}' +
    '.range{flex:1;display:flex;align-items:center;gap:8px;}' +
    '.range input[type="range"]{-webkit-appearance:none;appearance:none;flex:1;height:16px;margin:0;background:transparent;cursor:pointer;}' +
    '.range input[type="range"]::-webkit-slider-runnable-track{height:4px;border-radius:999px;' +
      'background:linear-gradient(90deg,var(--accent) 0 var(--fill,50%),var(--input) var(--fill,50%));}' +
    '.range input[type="range"]::-webkit-slider-thumb{-webkit-appearance:none;width:14px;height:14px;margin-top:-5px;border-radius:50%;background:#fff;' +
      'box-shadow:0 1px 3px rgba(0,0,0,.35);}' +
    '.value{flex:none;width:32px;text-align:right;font-size:12px;font-variant-numeric:tabular-nums;color:var(--muted);}' +
    '.divider{height:1px;margin:4px 8px;background:var(--line);}' +

    // The trigger's tooltip, drawn like Codex's own rail tooltips from its --tooltip-* variables
    // (fallbacks are the dark values measured on Codex 26.1120): to the right of the button.
    '.hint{position:fixed;z-index:2147483003;box-sizing:border-box;max-width:300px;pointer-events:none;white-space:nowrap;' +
      'padding:var(--tooltip-padding-block,5px) var(--tooltip-padding-inline,12px);border-radius:var(--tooltip-border-radius,16px);' +
      'border:1px solid var(--tooltip-border-color,rgba(223,223,223,.05));background:var(--tooltip-background-color,#2d2d2d);' +
      'color:var(--tooltip-text-color,#dfdfdf);box-shadow:var(--tooltip-box-shadow,0 8px 18px rgba(15,23,42,.2));' +
      'font-size:var(--tooltip-font-size,13px);font-weight:var(--tooltip-font-weight,430);line-height:var(--tooltip-line-height,18px);' +
      'letter-spacing:var(--tooltip-letter-spacing,normal);transform-origin:left center;opacity:0;transform:scale(.96);' +
      'transition:opacity .12s,transform .25s cubic-bezier(.2,0,0,1);}' +
    '.hint.show{opacity:1;transform:none;}' +
    // Notices float outside the panel, so the panel never changes size.
    '.toast{position:fixed;z-index:2147483001;max-width:300px;box-sizing:border-box;padding:7px 12px;border-radius:12px;' +
      'color:var(--fg);font:inherit;font-size:12.5px;line-height:1.4;background:color-mix(in srgb,var(--surface) 90%,transparent);' +
      'backdrop-filter:blur(8px);box-shadow:var(--overlay);pointer-events:none;opacity:0;transform:translateY(4px);' +
      'transition:opacity .15s,transform .15s;}' +
    '.toast.show{opacity:1;transform:none;}' +
    // Hovering an asset that is not in use shows a thumbnail beside the panel.
    '.preview{position:fixed;z-index:2147483001;padding:4px;border-radius:12px;background:color-mix(in srgb,var(--surface) 90%,transparent);' +
      'backdrop-filter:blur(8px);box-shadow:var(--overlay);pointer-events:none;opacity:0;transform:translateX(-4px);' +
      'transition:opacity .12s,transform .12s;}' +
    '.preview.show{opacity:1;transform:none;}' +
    '.preview img{display:block;max-width:240px;max-height:200px;border-radius:8px;}' +
    // Capped like the thumbnail: a portrait video would otherwise run far down past the window.
    '.preview video{display:block;width:auto;height:auto;max-width:240px;max-height:200px;border-radius:8px;}' +
    '.preview.frame:not(.loaded) video,.preview.frame.loaded .wait{display:none;}' +
    // A hovered video plays over its thumbnail once it has arrived, fading in on its first frame.
    '.preview .clip{position:absolute;left:4px;top:4px;width:calc(100% - 8px);height:calc(100% - 8px);object-fit:cover;' +
      'opacity:0;transition:opacity .2s;}' +
    '.preview .clip.playing{opacity:1;}' +
    '.preview .clip.solo{position:static;width:auto;height:auto;opacity:1;}' +
    // The loop start: a slider and an exact frame number.
    '.frame-input{-webkit-appearance:none;appearance:none;flex:none;width:calc(4ch + 14px);height:22px;box-sizing:border-box;margin:0;padding:0 6px;' +
      'font:inherit;font-size:12px;font-variant-numeric:tabular-nums;text-align:right;color:inherit;background:transparent;' +
      'border:1px solid var(--input);border-radius:6px;outline:none;}' +
    // Focus and selection stay neutral, like Codex's own fields, instead of the accent blue.
    '.frame-input:focus{border-color:var(--field-focus);}' +
    '.frame-input::selection,.rename::selection{background:var(--strong);color:inherit;}' +
    '.frame-input::-webkit-inner-spin-button,.frame-input::-webkit-outer-spin-button{-webkit-appearance:none;margin:0;}' +
    '.preview .wait{display:flex;align-items:center;justify-content:center;width:240px;height:135px;font-size:12px;color:var(--muted);}' +
    '@media (prefers-reduced-motion: reduce){.panel.opening,.panel.closing{animation:none;}.glow,.thumb{transition:none;}}';

  if (M.menu && M.menu.dispose) M.menu.dispose();

  var state = { backgrounds: [], intros: [], background: null, intro: null, strength: 0.5, message: '' };
  var host = document.createElement('div');
  host.id = 'overture-menu-host';
  var shadow = host.attachShadow({ mode: 'open' });
  var style = document.createElement('style');
  style.textContent = CSS;
  var trigger = document.createElement('button');
  trigger.type = 'button';
  trigger.className = 'trigger';
  trigger.innerHTML = ICON + '<span class="label">皮肤</span>';
  trigger.setAttribute('aria-label', '皮肤');
  trigger.setAttribute('aria-expanded', 'false');
  // The panel lives in its own host under <html>: the sidebar clips anything inside it.
  var panelHost = document.createElement('div');
  panelHost.id = 'overture-menu-panel';
  var panelShadow = panelHost.attachShadow({ mode: 'open' });
  var panel = document.createElement('div');
  panel.className = 'panel';
  panel.hidden = true;
  // Focusable itself: a press on a label or a blank part would otherwise send the focus to the
  // page, where Escape no longer closes the menu.
  panel.tabIndex = -1;
  // The tabs stay put above the scrolling list; the last tab chosen is remembered.
  var TAB_KEY = 'overture-menu-tab';
  var tab = 'background';
  try { if (localStorage.getItem(TAB_KEY) === 'intro') tab = 'intro'; } catch (e) {}
  var tabs = document.createElement('div');
  tabs.className = 'tabs';
  panel.appendChild(tabs);
  var scroller = document.createElement('div');
  scroller.className = 'scroll';
  panel.appendChild(scroller);
  var toast = document.createElement('div');
  toast.className = 'toast';
  toast.setAttribute('role', 'status');
  shadow.appendChild(style);
  shadow.appendChild(trigger);
  panelShadow.appendChild(style.cloneNode(true));
  panelShadow.appendChild(panel);
  panelShadow.appendChild(toast);
  var hint = document.createElement('div');
  hint.className = 'hint';
  hint.textContent = '皮肤';
  hint.setAttribute('aria-hidden', 'true');
  panelShadow.appendChild(hint);
  var preview = document.createElement('div');
  preview.className = 'preview';
  preview.setAttribute('aria-hidden', 'true');
  panelShadow.appendChild(preview);
  // The loop control's preview: the intro itself, sent once by Codex Overture.exe and seeked to
  // the chosen frame. Chromium draws it, so it is exactly the frame the loop starts on.
  var frameBubble = document.createElement('div');
  frameBubble.className = 'preview frame';
  frameBubble.setAttribute('aria-hidden', 'true');
  var frameVideo = document.createElement('video');
  frameVideo.muted = true;
  frameVideo.playsInline = true;
  frameVideo.preload = 'auto';
  frameBubble.appendChild(element('div', 'wait', '正在载入视频…'));
  frameBubble.appendChild(frameVideo);
  panelShadow.appendChild(frameBubble);
  document.documentElement.appendChild(panelHost);

  function send(type, data) {
    var payload = data || {};
    payload.type = type;
    if (typeof window[BINDING] === 'function') window[BINDING](JSON.stringify(payload));
  }

  function element(tag, className, text) {
    var node = document.createElement(tag);
    if (className) node.className = className;
    if (text !== undefined && text !== null) node.textContent = text;
    return node;
  }

  // No title attribute: the browser's own tooltip box looks out of place in Codex.
  function iconButton(className, glyph, title, onClick) {
    var button = element('button', className);
    button.type = 'button';
    button.setAttribute('aria-label', title);
    button.innerHTML = glyph;
    button.addEventListener('click', function (event) { event.stopPropagation(); onClick(); });
    return button;
  }

  // Row editing state survives re-renders, typed text included; it ends when the row is gone.
  var editingId = null;
  var editingDraft = null;
  // The data-focus key render() should focus next, instead of the one that had the focus.
  var focusNext = null;
  // A row being renamed keeps the focus under its new id once the host's state lists it.
  var renamedFocus = null;
  var confirmId = null;
  var confirmTimer = 0;
  var toastTimer = 0;
  var pointerHeld = false;
  // A rebuild waiting for the pointer to let go, see renderSoon.
  var renderPending = false;
  // Deleted, until the host's next state, which no longer lists it.
  var deletedId = null;
  // A loop start typed or dragged but not yet saved, so a state from the host does not undo it.
  var pendingLoop = null;

  // Notices from the host (imported, renamed, deleted, errors) show for a few seconds above the
  // panel, or beside it when there is no room. Placed again whenever the panel is, since a list
  // that grows while the notice shows would slide under it.
  function placeToast() {
    var box = panel.getBoundingClientRect();
    if (box.top - 10 - toast.offsetHeight >= 8) {
      toast.style.left = box.left + 'px';
      toast.style.bottom = (innerHeight - box.top + 10) + 'px';
    } else {
      toast.style.left = (box.right + 10) + 'px';
      toast.style.bottom = (innerHeight - box.bottom) + 'px';
    }
  }

  function showToast(text) {
    clearTimeout(toastTimer);
    toast.textContent = text;
    placeToast();
    toast.classList.remove('show');
    void toast.offsetWidth;
    toast.classList.add('show');
    toastTimer = setTimeout(hideToast, 4000);
  }

  function hideToast() {
    clearTimeout(toastTimer);
    toast.classList.remove('show');
  }

  // Thumbnails come from Codex Overture.exe on request and are kept for the session:
  // id -> data URL, or null when the file has no preview.
  var previews = {};
  var previewing = null;
  var previewTimer = 0;

  // Videos sent into the page by Codex Overture.exe, kept while the menu is open: id -> Blob URL.
  // The hover preview plays them and the loop control seeks them. One transfer runs at a time;
  // a video asked for meanwhile is fetched next, if it is still wanted by then.
  var MAX_VIDEOS = 4;
  var videoUrls = {};
  var videoFailed = {};
  var videoOrder = [];
  var videoInFlight = null;
  var videoWanted = null;
  var frameVideoId = null;
  var looped = null;

  // Open and not on its way out: the closing animation runs after the videos were released.
  function menuOpen() {
    return !panel.hidden && !panel.classList.contains('closing');
  }

  function schedulePreview(asset, kind, line) {
    clearTimeout(previewTimer);
    previewing = { asset: asset, kind: kind, line: line };
    previewTimer = setTimeout(function () {
      if (!(asset.id in previews)) send('preview', { id: asset.id, kind: kind });
      showPreview();
    }, 180);
  }

  function showPreview() {
    if (!previewing || !menuOpen()) return;
    // Both bubbles sit at the same place beside the panel; the frame preview comes back with the
    // next change of the loop start.
    hideFrame();
    var asset = previewing.asset;
    var url = previews[asset.id];
    // A video without a thumbnail (Windows cannot read every codec Codex plays, such as
    // HEVC) is still previewed by playing it.
    var playable = asset.video && !videoFailed[asset.id];
    if (url === null && !playable) { hidePreview(); return; }
    stopClip();
    preview.textContent = '';
    if (url) {
      var image = document.createElement('img');
      image.alt = '';
      image.addEventListener('load', placePreview);
      image.src = url;
      preview.appendChild(image);
    } else if (!(asset.video && videoUrls[asset.id])) {
      preview.appendChild(element('div', 'wait', url === null ? '正在载入视频…' : '正在生成预览…'));
    }
    if (asset.video) {
      if (videoUrls[asset.id]) startClip(videoUrls[asset.id]);
      else wantVideo(asset.id, previewing.kind);
    }
    placePreview();
    preview.classList.add('show');
  }

  // The hovered video, muted, looping from its first frame each time it is hovered.
  var clip = document.createElement('video');
  clip.className = 'clip';
  clip.muted = true;
  clip.loop = true;
  clip.playsInline = true;
  clip.addEventListener('playing', function () { clip.classList.add('playing'); });
  // Placed for the default 300×150 first; the real size changes the bubble's height.
  clip.addEventListener('loadedmetadata', function () { if (previewing) placePreview(); });
  // A video Codex cannot play either: keep the thumbnail if there is one, else close.
  clip.addEventListener('error', function () {
    if (!clip.getAttribute('src') || !previewing) return;
    videoFailed[previewing.asset.id] = true;
    if (!preview.querySelector('img')) hidePreview();
  });

  // Into a preview showPreview has just emptied: beside the thumbnail, or alone without one.
  function startClip(url) {
    clip.classList.toggle('solo', !preview.querySelector('img'));
    preview.appendChild(clip);
    clip.src = url;
    clip.currentTime = 0;
    clip.play().catch(function () {});
  }

  function stopClip() {
    clip.pause();
    clip.classList.remove('playing');
    if (clip.hasAttribute('src')) { clip.removeAttribute('src'); clip.load(); }
    if (clip.parentNode) clip.remove();
  }

  function hidePreview() {
    clearTimeout(previewTimer);
    previewing = null;
    stopClip();
    preview.classList.remove('show');
  }

  // Beside the panel, level with the given row, kept inside the window.
  function placeBeside(bubble, anchor) {
    var box = panel.getBoundingClientRect();
    var row = anchor.getBoundingClientRect();
    var height = bubble.offsetHeight;
    var top = row.top + row.height / 2 - height / 2;
    bubble.style.left = (box.right + 10) + 'px';
    bubble.style.top = Math.max(8, Math.min(top, innerHeight - height - 8)) + 'px';
  }

  function placePreview() {
    if (previewing) placeBeside(preview, previewing.line);
  }

  function wantVideo(id, kind) {
    if (videoUrls[id] || videoFailed[id]) return;
    if (videoInFlight) {
      if (videoInFlight !== id) videoWanted = { id: id, kind: kind };
      return;
    }
    videoInFlight = id;
    send('video', { id: id, kind: kind });
  }

  // Ids are folder/file names, so a deleted or renamed asset's id can come back for another
  // file. Whatever was cached for an id that appeared or disappeared is dropped.
  function assetIds(from) {
    return (from.backgrounds || []).concat(from.intros || []).map(function (asset) { return asset.id; });
  }

  function forgetAsset(id) {
    delete previews[id];
    delete videoFailed[id];
    if (!videoUrls[id]) return;
    if (frameVideoId === id) unloadFrameVideo();
    URL.revokeObjectURL(videoUrls[id]);
    delete videoUrls[id];
    videoOrder = videoOrder.filter(function (other) { return other !== id; });
  }

  // Asked for by the loop control or the hover preview.
  function wanted(id) {
    return (looped && looped.item.id === id) || (previewing && previewing.asset.id === id);
  }

  function videoInUse(id) {
    return wanted(id) || frameVideoId === id;
  }

  function unloadFrameVideo() {
    frameVideo.removeAttribute('src');
    frameVideo.load();
    frameBubble.classList.remove('loaded');
    frameVideoId = null;
  }

  // The host has put the video into window.__overturePreviewVideoUrl, or left it empty when the
  // file could not be sent.
  function videoArrived(id) {
    var url = window.__overturePreviewVideoUrl;
    window.__overturePreviewVideoUrl = null;
    videoInFlight = null;
    if (!menuOpen() || assetIds(state).indexOf(id) < 0) {
      // Closed meanwhile, or the asset was renamed or deleted while its video travelled.
      if (url) URL.revokeObjectURL(url);
      if (!menuOpen()) { videoWanted = null; return; }
      fetchWanted();
      return;
    }
    if (url) {
      videoUrls[id] = url;
      videoOrder.push(id);
      for (var i = 0; videoOrder.length > MAX_VIDEOS && i < videoOrder.length;) {
        var old = videoOrder[i];
        if (videoInUse(old)) { i++; continue; }
        videoOrder.splice(i, 1);
        URL.revokeObjectURL(videoUrls[old]);
        delete videoUrls[old];
      }
    } else {
      videoFailed[id] = true;
    }
    if (looped && looped.item.id === id) showFrame(looped.item, looped.frame, looped.anchor);
    if (previewing && previewing.asset.id === id) showPreview();
    fetchWanted();
  }

  // The video asked for while another one travelled, if it is still wanted.
  function fetchWanted() {
    var next = videoWanted;
    videoWanted = null;
    if (next && wanted(next.id)) wantVideo(next.id, next.kind);
  }

  // Frame n's time, a quarter frame in, as Codex Overture.exe seeks for the real loop.
  function seekTime(item, frame) {
    return (frame - 1 + 0.25) * item.end / item.frames;
  }

  function showFrame(item, frame, anchor) {
    if (!item || !frame) { hideFrame(); return; }
    // Codex cannot play this intro either: no frame to show, rather than a lasting 「载入中」.
    if (videoFailed[item.id]) { hideFrame(); return; }
    // The hover preview sits in the same place; changing the loop start is what matters now.
    hidePreview();
    looped = { item: item, frame: frame, anchor: anchor };
    var url = videoUrls[item.id];
    if (!url) {
      frameBubble.classList.remove('loaded');
      wantVideo(item.id, 'intro');
    } else if (frameVideoId !== item.id) {
      frameVideoId = item.id;
      frameBubble.classList.remove('loaded');
      frameVideo.src = url;
    } else if (frameBubble.classList.contains('loaded') || frameVideo.readyState >= 2) {
      // Already loaded, maybe while another intro's bubble said 「载入中」: loadeddata will not
      // come again, so the bubble is marked loaded here.
      frameBubble.classList.add('loaded');
      frameVideo.currentTime = seekTime(item, frame);
    }
    placeBeside(frameBubble, anchor);
    frameBubble.classList.add('show');
  }

  function hideFrame() {
    looped = null;
    frameBubble.classList.remove('show');
  }

  // Closing the menu frees every video it was given.
  function releaseVideos() {
    hideFrame();
    stopClip();
    unloadFrameVideo();
    Object.keys(videoUrls).forEach(function (id) { URL.revokeObjectURL(videoUrls[id]); });
    videoUrls = {};
    videoFailed = {};
    videoOrder = [];
    videoWanted = null;
  }

  frameVideo.addEventListener('error', function () {
    if (!frameVideo.getAttribute('src') || frameVideoId === null) return;
    videoFailed[frameVideoId] = true;
    hideFrame();
  });
  frameVideo.addEventListener('loadeddata', function () {
    frameBubble.classList.add('loaded');
    if (looped && looped.item.id === frameVideoId) {
      frameVideo.currentTime = seekTime(looped.item, looped.frame);
      placeBeside(frameBubble, looped.anchor);
    }
  });

  // Where each list's highlight was, so it can slide from there after a re-render.
  var glowAt = { background: null, intro: null };

  // 确认删除 goes away by itself, but not mid-entry: a re-render would take a rename or a typed
  // loop frame away, so it waits until that is done.
  function expireConfirm(id, delay) {
    clearTimeout(confirmTimer);
    confirmTimer = setTimeout(function () {
      if (confirmId !== id) return;
      // Text being typed (a rename or a frame number); a focused slider does not count.
      var field = panelShadow.activeElement;
      var typing = field && field.tagName === 'INPUT' && field.type !== 'range';
      // A slider being dragged: a re-render would end the drag before its change is sent.
      if (editingId !== null || typing || pointerHeld || (drag && drag.active)) { expireConfirm(id, 500); return; }
      confirmId = null;
      render();
    }, delay);
  }

  // A rebuild while a button is held would replace what was pressed: the click never arrives and
  // a slider drag ends before its change. Then it waits until that click is done.
  function renderSoon() {
    if (pointerHeld) { renderPending = true; return; }
    render();
  }

  // Keys typed into a field stay there instead of reaching Codex's own shortcuts; Escape may go
  // on to the panel, which closes the menu. Tab goes on too, for the panel's tab order.
  // onKeydown sees each keydown.
  function trapKeys(input, passEscape, onKeydown) {
    ['keydown', 'keypress', 'keyup'].forEach(function (type) {
      input.addEventListener(type, function (event) {
        if (event.key !== 'Tab' && (!passEscape || event.key !== 'Escape')) event.stopPropagation();
        if (type === 'keydown') onKeydown(event);
      });
    });
  }

  function stopEditing() {
    editingId = null;
    editingDraft = null;
  }

  function dropConfirm() {
    confirmId = null;
    clearTimeout(confirmTimer);
  }

  function renameField(asset, kind) {
    var input = document.createElement('input');
    input.className = 'rename';
    var fresh = editingDraft === null;
    input.value = fresh ? asset.name : editingDraft;
    input.maxLength = 80;
    var done = false;
    function finish(save, fromKey) {
      if (done) return;
      done = true;
      stopEditing();
      if (fromKey) focusNext = 'row:' + kind + ':' + asset.id;
      var name = input.value.trim();
      if (save && name && name !== asset.name) {
        // The host keeps the folder and the extension; the row comes back under that id.
        var dot = asset.id.lastIndexOf('.');
        var renamedId = asset.id.slice(0, asset.id.indexOf('/') + 1) + name + (dot > 0 ? asset.id.slice(dot) : '');
        renamedFocus = { from: 'row:' + kind + ':' + asset.id, to: 'row:' + kind + ':' + renamedId };
        send('rename-' + kind, { id: asset.id, name: name });
      }
      renderSoon();
    }
    trapKeys(input, false, function (event) {
      // Tab saves like Enter and hands the focus back to the row: left to blur, the rebuild would
      // take away the control Tab was moving to, and the focus would drop out of the menu.
      if (event.key === 'Enter' || event.key === 'Tab') { event.preventDefault(); finish(true, true); }
      if (event.key === 'Escape') { event.preventDefault(); finish(false, true); }
    });
    input.addEventListener('click', function (event) { event.stopPropagation(); });
    input.addEventListener('input', function () { editingDraft = input.value; });
    // Clicking elsewhere keeps the new name, like renaming a chat in Codex. A field that a
    // re-render took away was not the user's doing: its replacement carries on.
    input.addEventListener('blur', function () {
      // Chromium blurs a focused field it is about to remove, while it is still in the page, so a
      // rebuild counts as one too.
      if (rebuilding || !input.isConnected) { done = true; return; }
      // Another window took the focus (say, to copy a name): the field waits, and gets the
      // focus back with the window.
      if (!document.hasFocus()) return;
      // Decided once the key that caused it is handled: Codex answers Escape on window, before
      // the field sees it, by moving the focus into Codex, and that Escape still cancels.
      setTimeout(function () { finish(true); }, 0);
    });
    setTimeout(function () {
      if (!input.isConnected) return;
      input.focus();
      if (fresh) input.select();
    }, 0);
    return input;
  }

  // Selecting shows at once; the host's next state confirms it (or puts it back).
  function choose(kind, id) {
    if (kind === 'background') {
      state.background = id;
      (state.backgrounds || []).forEach(function (asset) { if (asset.id === id) state.strength = asset.strength; });
    } else {
      state.intro = id;
    }
    stopEditing();
    dropConfirm();
    render();
    send('select-' + kind, { id: id });
  }

  // One asset row: the whole row selects it; rename and delete appear on hover.
  // The 无 rows (asset null) can only be selected.
  function row(label, asset, kind, selected) {
    var line = element('div', 'row');
    line.setAttribute('data-selected', selected ? 'true' : 'false');
    var id = asset ? asset.id : null;
    if (asset) line.setAttribute('data-id', id);
    line.setAttribute('data-focus', 'row:' + kind + ':' + (id || ''));
    var badge = element('span', 'badge');
    badge.innerHTML = !asset ? GLYPHS.none : (asset.video ? GLYPHS.video : GLYPHS.image);
    line.appendChild(badge);
    if (asset && editingId === id) {
      line.appendChild(renameField(asset, kind));
      return line;
    }
    line.tabIndex = 0;
    line.setAttribute('role', 'button');
    var name = element('span', 'name', label);
    line.appendChild(name);
    if (asset) {
      var tools = element('span', 'tools' + (confirmId === id ? ' confirming' : ''));
      if (confirmId === id) {
        var confirm = element('button', 'confirm', '确认删除');
        confirm.setAttribute('data-focus', 'confirm:' + kind + ':' + id);
        confirm.type = 'button';
        confirm.addEventListener('click', function (event) {
          event.stopPropagation();
          // A double click or a repeated Enter would ask again for a file already gone. The
          // focus goes to the row first: a disabled button drops it out of the menu.
          line.focus({ preventScroll: true });
          confirm.disabled = true;
          deletedId = id;
          dropConfirm();
          send('delete-' + kind, { id: id });
        });
        tools.appendChild(confirm);
      } else {
        var pencil = iconButton('tool', GLYPHS.pencil, '改名', function () { editingId = id; editingDraft = null; dropConfirm(); render(); });
        pencil.setAttribute('data-focus', 'rename:' + kind + ':' + id);
        tools.appendChild(pencil);
        var trash = iconButton('tool danger', GLYPHS.trash, '删除', function () {
          focusNext = 'confirm:' + kind + ':' + id;
          confirmId = id;
          expireConfirm(id, 4000);
          render();
        });
        trash.setAttribute('data-focus', 'delete:' + kind + ':' + id);
        tools.appendChild(trash);
      }
      line.appendChild(tools);
    }
    if (selected) {
      var check = element('span', 'check');
      check.innerHTML = GLYPHS.check;
      line.appendChild(check);
    }
    if (asset) line.addEventListener('pointerdown', function (event) { startPress(event, line, kind); });
    // A selected background is already on screen; an intro only shows at launch, so every
    // intro can be previewed.
    if (asset && (!selected || kind === 'intro')) {
      line.addEventListener('mouseenter', function () { if (!drag || !drag.active) schedulePreview(asset, kind, line); });
      line.addEventListener('mouseleave', hidePreview);
    }
    // Not the row just deleted: a repeated Enter on 确认删除 lands on it once the focus moved.
    // 无 (id null) is never the deleted one.
    function pick() { if (!selected && (id === null || id !== deletedId)) choose(kind, id); }
    activate(line, pick);
    return line;
  }

  // The last row of each list opens the file picker.
  function addRow(label, type) {
    var line = element('div', 'row add');
    line.tabIndex = 0;
    line.setAttribute('data-focus', 'add:' + type);
    line.setAttribute('role', 'button');
    var badge = element('span', 'badge');
    badge.innerHTML = GLYPHS.plus;
    line.appendChild(badge);
    line.appendChild(element('span', 'name', label));
    activate(line, function () { send(type); });
    return line;
  }

  // A row works like a button: a click, Enter or Space. Enter on its rename or delete button
  // belongs to that button.
  function activate(line, action) {
    line.addEventListener('click', action);
    line.addEventListener('keydown', function (event) {
      if (event.target !== line) return;
      if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); event.stopPropagation(); action(); }
    });
  }

  function list(kind, noneLabel, assets, selectedId, importLabel) {
    var box = element('div', 'list');
    var glow = element('div', 'glow');
    box.appendChild(glow);
    box.appendChild(row(noneLabel, null, kind, !selectedId));
    (assets || []).forEach(function (asset) {
      box.appendChild(row(asset.name, asset, kind, asset.id === selectedId));
    });
    box.appendChild(addRow(importLabel, 'import-' + kind));
    box.glow = glow;
    box.kind = kind;
    return box;
  }

  // Dragging an asset row reorders its list, like Codex's sidebar (dnd-kit there): the drag
  // starts once the pointer has moved 6 px, so a click still selects; a copy of the row follows
  // the pointer, the other rows slide aside, and on release the row drops into place without
  // an animation. Escape cancels. 无 and the import row stay where they are.
  var DRAG_DISTANCE = 6;
  var drag = null;

  function startPress(event, line, kind) {
    if (event.button !== 0 || drag || editingId !== null || event.target.closest('.tools')) return;
    drag = { line: line, kind: kind, pointerId: event.pointerId, startX: event.clientX, startY: event.clientY, active: false };
    document.addEventListener('pointermove', onDragMove, true);
    document.addEventListener('pointerup', onDragEnd, true);
    document.addEventListener('pointercancel', cancelDrag, true);
    document.addEventListener('keydown', onDragKey, true);
  }

  function activateDrag() {
    var line = drag.line;
    var box = line.parentNode;
    var rows = Array.prototype.filter.call(box.children, function (node) {
      return node.classList.contains('row') && node.hasAttribute('data-id');
    });
    var rect = line.getBoundingClientRect();
    drag.box = box;
    drag.rows = rows;
    drag.from = drag.to = rows.indexOf(line);
    drag.step = rect.height;
    drag.top = rect.top;
    drag.minTop = rows[0].getBoundingClientRect().top;
    drag.maxTop = rows[rows.length - 1].getBoundingClientRect().top;
    var ghost = line.cloneNode(true);
    ghost.classList.add('drag-ghost');
    ghost.removeAttribute('tabindex');
    ghost.style.left = rect.left + 'px';
    ghost.style.top = rect.top + 'px';
    ghost.style.maxWidth = rect.width + 'px';
    ghost.style.fontFamily = panel.style.fontFamily;
    panelShadow.appendChild(ghost);
    drag.ghost = ghost;
    rows.forEach(function (row) { if (row !== line) row.classList.add('shifting'); });
    line.classList.add('drag-source');
    box.classList.add('dragging');
    panel.classList.add('dragging');
    drag.active = true;
    hidePreview();
  }

  function onDragMove(event) {
    if (!drag || event.pointerId !== drag.pointerId) return;
    var dy = event.clientY - drag.startY;
    if (!drag.active) {
      if (Math.abs(dy) < DRAG_DISTANCE && Math.abs(event.clientX - drag.startX) < DRAG_DISTANCE) return;
      if (!drag.line.isConnected) { endDrag(); return; }
      activateDrag();
    }
    event.preventDefault();
    var top = Math.max(drag.minTop, Math.min(drag.maxTop, drag.top + dy));
    drag.ghost.style.top = top + 'px';
    var to = Math.max(0, Math.min(drag.rows.length - 1, Math.round((top - drag.minTop) / drag.step)));
    if (to === drag.to) return;
    drag.to = to;
    drag.rows.forEach(function (row, index) {
      if (index === drag.from) return;
      var shift = 0;
      if (drag.from < to && index > drag.from && index <= to) shift = -drag.step;
      if (drag.from > to && index >= to && index < drag.from) shift = drag.step;
      row.style.transform = shift ? 'translateY(' + shift + 'px)' : '';
    });
  }

  function onDragEnd(event) {
    if (!drag || event.pointerId !== drag.pointerId) return;
    var done = drag;
    endDrag();
    if (!done.active) return; // a click: the row's own handler selects it
    // The click that follows the release must not select the row.
    var swallow = function (click) { click.stopPropagation(); click.preventDefault(); };
    document.addEventListener('click', swallow, { capture: true, once: true });
    setTimeout(function () { document.removeEventListener('click', swallow, true); }, 0);
    if (done.to === done.from) { render(); return; }
    var key = done.kind === 'background' ? 'backgrounds' : 'intros';
    // By id, from the rows that were dragged: a state from the host may have replaced the list
    // meanwhile (an asset deleted, say), so positions in it no longer match the screen.
    var ids = done.rows.map(function (row) { return row.getAttribute('data-id'); });
    ids.splice(done.to, 0, ids.splice(done.from, 1)[0]);
    var current = state[key] || [];
    var byId = {};
    current.forEach(function (asset) { byId[asset.id] = asset; });
    var assets = ids.filter(function (id) { return byId[id]; }).map(function (id) { return byId[id]; });
    current.forEach(function (asset) { if (ids.indexOf(asset.id) < 0) assets.push(asset); });
    state[key] = assets;
    glowAt[done.kind] = null;
    render();
    send('reorder', { kind: done.kind, ids: assets.map(function (asset) { return asset.id; }) });
  }

  function onDragKey(event) {
    if (!drag || event.key !== 'Escape') return;
    event.stopPropagation();
    event.preventDefault();
    cancelDrag();
    // Codex blurred the row on this Escape and is about to focus its composer: with the focus back
    // in the menu, that is taken back as after a cancelled rename, and the next Escape closes.
    if (!panelShadow.activeElement) panel.focus({ preventScroll: true });
  }

  function cancelDrag() {
    if (!drag) return;
    var wasActive = drag.active;
    endDrag();
    if (wasActive) render();
  }

  function endDrag() {
    if (!drag) return;
    document.removeEventListener('pointermove', onDragMove, true);
    document.removeEventListener('pointerup', onDragEnd, true);
    document.removeEventListener('pointercancel', cancelDrag, true);
    document.removeEventListener('keydown', onDragKey, true);
    if (drag.ghost) drag.ghost.remove();
    if (drag.box) drag.box.classList.remove('dragging');
    panel.classList.remove('dragging');
    drag = null;
  }

  // A two-option switch whose highlight slides; used for the tabs and for 铺满方式.
  function segmented(options, value, onPick) {
    var segments = element('div', 'segments');
    segments.appendChild(element('span', 'thumb'));
    function show(current) {
      segments.setAttribute('data-second', current === options[1][0] ? 'true' : 'false');
      segments.querySelectorAll('button').forEach(function (button) {
        button.setAttribute('aria-pressed', button.value === current ? 'true' : 'false');
      });
    }
    options.forEach(function (option) {
      var button = element('button', null, option[1]);
      button.type = 'button';
      button.value = option[0];
      button.setAttribute('data-focus', 'segment:' + option[0]);
      button.addEventListener('click', function () {
        if (button.getAttribute('aria-pressed') === 'true') return;
        show(option[0]);
        onPick(option[0]);
      });
      segments.appendChild(button);
    });
    show(value);
    return segments;
  }

  // Puts the highlight under the selected row, sliding from where it was before.
  function placeGlow(box) {
    var selected = box.querySelector('.row[data-selected="true"]');
    var glow = box.glow;
    if (!selected) { glow.style.opacity = '0'; return; }
    var target = selected.offsetTop;
    var from = glowAt[box.kind];
    glow.classList.add('still');
    glow.style.transform = 'translateY(' + (from === null ? target : from) + 'px)';
    void glow.offsetWidth;
    glow.classList.remove('still');
    glow.style.transform = 'translateY(' + target + 'px)';
    glowAt[box.kind] = target;
  }

  function layoutControl() {
    var wrap = element('div', 'control' + (state.background ? '' : ' disabled'));
    wrap.appendChild(element('span', 'label', '铺满方式'));
    var segments = segmented([['card', '聊天区'], ['window', '窗口']], state.layout || 'card', function (value) {
      state.layout = value;
      send('layout', { value: value });
    });
    // With 无 there is no background to lay out; disabled also keeps the keyboard off it.
    if (!state.background) segments.querySelectorAll('button').forEach(function (button) { button.disabled = true; });
    wrap.appendChild(segments);
    return wrap;
  }

  function strengthControl() {
    var wrap = element('label', 'control' + (state.background ? '' : ' disabled'));
    wrap.appendChild(element('span', 'label', '背景深浅'));
    var box = element('span', 'range');
    var range = document.createElement('input');
    range.type = 'range';
    range.setAttribute('data-focus', 'strength');
    range.min = '0';
    range.max = '100';
    range.value = String(Math.round((state.strength || 0) * 100));
    range.disabled = !state.background;
    var readout = element('span', 'value');
    function show() {
      range.style.setProperty('--fill', range.value + '%');
      readout.textContent = range.value + '%';
    }
    show();
    range.addEventListener('input', function () {
      show();
      if (M.setStrength) M.setStrength(range.value / 100);
    });
    range.addEventListener('change', function () {
      var value = range.value / 100;
      state.strength = value;
      (state.backgrounds || []).forEach(function (asset) { if (asset.id === state.background) asset.strength = value; });
      send('strength', { id: state.background, value: value });
    });
    box.appendChild(range);
    box.appendChild(readout);
    wrap.appendChild(box);
    return wrap;
  }

  // 循环起点 for the intro in use: 0 means no loop, n loops from frame n to the end.
  function loopControl() {
    var item = null;
    (state.intros || []).forEach(function (intro) { if (intro.id === state.intro) item = intro; });
    // A frame still being dragged or typed when a new state arrived is what the control shows.
    if (item && pendingLoop && pendingLoop.id === item.id) item.loop = pendingLoop.frame;
    var max = item ? item.frames : 0;
    var line = element('div', 'control' + (max > 0 ? '' : ' disabled'));
    line.appendChild(element('span', 'label', '循环起点'));
    var box = element('span', 'range');
    var range = document.createElement('input');
    range.type = 'range';
    range.setAttribute('data-focus', 'loop-range');
    range.min = '0';
    range.max = String(max);
    range.step = '1';
    var number = document.createElement('input');
    number.type = 'number';
    number.setAttribute('data-focus', 'loop-number');
    number.className = 'frame-input';
    number.min = '0';
    number.max = String(max);
    number.step = '1';
    // With 无 selected there is nothing to loop; disabled also keeps Tab out of the fields.
    range.disabled = number.disabled = max === 0;
    box.appendChild(range);
    box.appendChild(number);
    line.appendChild(box);

    var current = item ? Math.max(0, Math.min(item.loop || 0, max)) : 0;
    function show(value) {
      range.value = String(value);
      if (number !== panelShadow.activeElement) number.value = String(value);
      range.style.setProperty('--fill', (max ? value / max * 100 : 0) + '%');
    }
    var saveTimer = 0;
    function set(value) {
      if (!item) return;
      current = Math.max(0, Math.min(max, Math.round(value) || 0));
      show(current);
      showFrame(item, current, line);
      // Kept at once, so a rebuild before the save shows this frame and not the old one.
      item.loop = current;
      pendingLoop = { id: item.id, frame: current };
      clearTimeout(saveTimer);
      saveTimer = setTimeout(function () {
        pendingLoop = null;
        send('loop', { id: item.id, frame: current });
      }, 300);
    }
    show(current);
    number.value = String(current);

    var dragging = false;
    range.addEventListener('input', function () { set(Number(range.value)); });
    // Moved with the arrow keys, then left: no pointer release or mouse leave closes the frame.
    // The frame shows while the control is hovered, dragged or typed into, and goes after the last.
    function settle() {
      if (!dragging && !line.matches(':hover') && panelShadow.activeElement !== number) hideFrame();
    }
    range.addEventListener('blur', settle);
    range.addEventListener('pointerdown', function () {
      dragging = true;
      document.addEventListener('pointerup', function () { dragging = false; settle(); }, { once: true, capture: true });
    });
    number.addEventListener('input', function () {
      if (number.value !== '' && !isNaN(Number(number.value))) set(Number(number.value));
    });
    number.addEventListener('blur', function () {
      number.value = String(current);
      settle();
    });
    number.addEventListener('focus', function () {
      // Selected when the user comes to the field. A rebuild handing the focus back mid-typing
      // puts the caret at the end instead: Chromium starts it before the digits (typing 0
      // after 12 gave 012), and a number field has no setSelectionRange, but setting its value
      // moves the caret to the end.
      if (!rebuilding) number.select();
      else { var typed = number.value; number.value = ''; number.value = typed; }
      showFrame(item, current, line);
    });
    trapKeys(number, true, function (event) {
      if (event.key === 'Escape') number.value = String(current);
      // Enter confirms the frame (already saved as typed) and stays in the field.
      if (event.key === 'Enter') { event.preventDefault(); number.value = String(current); number.select(); }
    });
    line.addEventListener('mouseenter', function () { if (max > 0) showFrame(item, current, line); });
    line.addEventListener('mouseleave', settle);
    return line;
  }

  function showTab(value) {
    tab = value;
    // Bubbles beside the panel belong to the page being left.
    hideFrame();
    hidePreview();
    try { localStorage.setItem(TAB_KEY, value); } catch (e) {}
    scroller.querySelectorAll('.page').forEach(function (page) {
      page.setAttribute('aria-hidden', page.getAttribute('data-tab') === value ? 'false' : 'true');
    });
    scroller.scrollTop = 0;
  }

  function page(name, children) {
    var node = element('div', 'page');
    node.setAttribute('data-tab', name);
    node.setAttribute('aria-hidden', tab === name ? 'false' : 'true');
    children.forEach(function (child) { node.appendChild(child); });
    return node;
  }

  var rebuilding = false;

  function render() {
    if (rebuilding) return;
    rebuilding = true;
    try { rebuild(); }
    finally { rebuilding = false; }
  }

  function rebuild() {
    renderPending = false;
    // Rebuilding drops the focus; the control that had it (or the one asked for) gets it back.
    var focused = panelShadow.activeElement;
    var key = focusNext || (focused && panel.contains(focused) ? focused.getAttribute('data-focus') : null);
    var byKeyboard = Boolean(focused && focused.matches(':focus-visible'));
    focusNext = null;
    endDrag();
    hidePreview();
    hideFrame();
    var top = scroller.scrollTop;
    tabs.textContent = '';
    tabs.appendChild(segmented([['background', '背景'], ['intro', '开场动画']], tab, showTab));
    scroller.textContent = '';
    var backgrounds = list('background', '无', state.backgrounds, state.background, '导入背景');
    var intros = list('intro', '无', state.intros, state.intro, '导入开场动画');
    var pages = element('div', 'pages');
    pages.appendChild(page('background', [backgrounds, element('div', 'divider'), layoutControl(), strengthControl()]));
    pages.appendChild(page('intro', [intros, element('div', 'divider'), loopControl()]));
    scroller.appendChild(pages);
    scroller.scrollTop = top;
    placeGlow(backgrounds);
    placeGlow(intros);
    if (toast.classList.contains('show')) placeToast();
    if (key) restoreFocus(key, byKeyboard);
  }

  // A row's buttons fall back to the row, and a row that is gone to the selected one of the tab
  // in view. 确认删除 goes back to 删除 for the keyboard; after the mouse that button is collapsed.
  function restoreFocus(key, byKeyboard) {
    var keys = [key];
    if (renamedFocus && key === renamedFocus.from) keys.push(renamedFocus.to);
    if (byKeyboard && key.indexOf('confirm:') === 0) keys.push('delete:' + key.slice(8));
    keys.push(key.replace(/^(rename|delete|confirm):/, 'row:'));
    for (var i = 0; i < keys.length; i++) {
      var target = scroller.querySelector('[data-focus="' + window.CSS.escape(keys[i]) + '"]');
      if (!target || target.disabled) continue;
      target.focus({ preventScroll: true });
      // One that cannot take it is passed over for the next key.
      if (panelShadow.activeElement === target) return;
    }
    focusSelected();
  }

  function focusSelected() {
    var target = scroller.querySelector('.page[data-tab="' + tab + '"] .row[data-selected="true"]');
    if (target) target.focus({ preventScroll: true });
  }

  function position() {
    var rect = trigger.getBoundingClientRect();
    var left = Math.max(8, Math.min(rect.left, innerWidth - PANEL_WIDTH - 8));
    panel.style.left = left + 'px';
    var originX = Math.round(rect.left + rect.width / 2 - left) + 'px';
    if (rect.top > innerHeight / 2) {
      panel.style.top = '';
      panel.style.bottom = (innerHeight - rect.top + 10) + 'px';
      panel.style.setProperty('--origin', originX + ' 100%');
    } else {
      panel.style.bottom = '';
      panel.style.top = (rect.bottom + 10) + 'px';
      panel.style.setProperty('--origin', originX + ' 0');
    }
    if (toast.classList.contains('show')) placeToast();
  }

  // Colours come from Codex's theme variables; the font and colour scheme are copied, since
  // the panel sits outside the app tree and inherits nothing from it.
  function matchCodex() {
    var font = getComputedStyle(document.body).fontFamily;
    var scheme = getComputedStyle(document.documentElement).colorScheme || 'normal';
    [host, panelHost].forEach(function (node) { node.style.colorScheme = scheme; });
    [panel, toast, preview, frameBubble].forEach(function (node) { node.style.fontFamily = font; });
  }

  var closeTimer = 0;
  function setOpen(open) {
    clearTimeout(closeTimer);
    // Opened from the keyboard, the mouse may still rest on 皮肤 with its tooltip up.
    hideHint();
    trigger.setAttribute('aria-expanded', open ? 'true' : 'false');
    if (!open) {
      cancelDrag();
      dropConfirm();
      hideToast();
      hidePreview();
      releaseVideos();
      if (panel.hidden) return;
      panel.classList.remove('opening');
      panel.classList.add('closing');
      closeTimer = setTimeout(function () { panel.hidden = true; panel.classList.remove('closing'); }, 160);
      return;
    }
    panel.classList.remove('closing');
    panel.hidden = false;
    glowAt = { background: null, intro: null };
    matchCodex();
    render();
    position();
    panel.classList.remove('opening');
    void panel.offsetWidth;
    panel.classList.add('opening');
    send('menu-open');
  }

  // Like Codex's rail: the tooltip shows after a short pause and not while the menu is open; the
  // floating button already carries its label.
  var hintTimer = 0;
  function hideHint() {
    clearTimeout(hintTimer);
    hint.classList.remove('show');
  }
  trigger.addEventListener('mouseenter', function () {
    clearTimeout(hintTimer);
    if (host.classList.contains('floating') || !panel.hidden) return;
    hintTimer = setTimeout(function () {
      var rect = trigger.getBoundingClientRect();
      hint.style.fontFamily = panel.style.fontFamily;
      hint.style.left = (rect.right + 2) + 'px';
      hint.style.top = (rect.top + rect.height / 2 - hint.offsetHeight / 2) + 'px';
      hint.classList.add('show');
    }, 200);
  });
  trigger.addEventListener('mouseleave', hideHint);
  trigger.addEventListener('pointerdown', hideHint);
  trigger.addEventListener('click', function (event) {
    var open = panel.hidden || panel.classList.contains('closing');
    setOpen(open);
    // Opened from the keyboard: the panel comes after all of Codex in tab order, so the focus
    // is carried into it.
    if (open && event.detail === 0) focusSelected();
  });
  // Escape closes the menu, back to the button; Shift+Tab out of it closes it too.
  trigger.addEventListener('keydown', function (event) {
    if (!menuOpen()) return;
    if (event.key === 'Escape') {
      event.preventDefault();
      event.stopPropagation();
      setOpen(false);
    } else if (event.key === 'Tab' && event.shiftKey) {
      // Back into Codex: the menu would stay open where Escape no longer reaches it.
      setOpen(false);
    } else if (event.key === 'Tab') {
      // The panel comes after all of Codex in tab order: Tab from the button goes into it, so
      // the menu is not left open behind a focus that wandered off into Codex.
      event.preventDefault();
      event.stopPropagation();
      focusSelected();
    }
  });
  panel.addEventListener('keydown', function (event) {
    if (event.key === 'Tab' && event.shiftKey && isFirstStop(panelShadow.activeElement)) {
      // Before the panel in tab order is the end of Codex, not 皮肤: step back to the button,
      // which the menu belongs to, and leave the menu open.
      event.preventDefault();
      event.stopPropagation();
      trigger.focus({ preventScroll: true });
      return;
    }
    if (event.key === 'Tab' && !event.shiftKey && isLastStop(panelShadow.activeElement)) {
      // After the panel in tab order is nothing of the menu's: the focus would leave it open where
      // Escape no longer reaches it, so it closes as the focus goes.
      setOpen(false);
      return;
    }
    if (event.key !== 'Escape' || drag) return;
    event.preventDefault();
    event.stopPropagation();
    setOpen(false);
    trigger.focus({ preventScroll: true });
  });
  // The controls Tab reaches in the panel, in order. The other tab's page keeps its boxes but is
  // hidden, which Tab skips.
  function tabStops() {
    return [].filter.call(panel.querySelectorAll('button,input,[tabindex="0"]'), function (node) {
      return !node.disabled && node.tabIndex >= 0 && node.getClientRects().length > 0 &&
        getComputedStyle(node).visibility !== 'hidden';
    });
  }
  // The first one (or the panel itself, after a press on a blank part).
  function isFirstStop(element) {
    return !element || element === panel || tabStops()[0] === element;
  }
  function isLastStop(element) {
    var stops = tabStops();
    return Boolean(element) && stops[stops.length - 1] === element;
  }
  panel.addEventListener('focusout', function (event) {
    var next = event.relatedTarget;
    if (!next || panel.contains(next) || next === host || next === trigger || next === panelHost || !menuOpen()) return;
    // Codex answers Escape, before the menu sees it, by blurring the field and a moment later
    // focusing its composer. An Escape the menu kept open for (a cancelled rename) takes it back.
    if (performance.now() - escapedAt < 500) {
      var back = event.target;
      setTimeout(function () { if (menuOpen()) (back.isConnected ? back : panel).focus({ preventScroll: true }); }, 0);
      return;
    }
    setOpen(false);
  });
  // When the last Escape inside the menu was pressed.
  var escapedAt = -Infinity;
  function noteEscape(event) {
    if (event.key === 'Escape' && event.composedPath().indexOf(panelHost) >= 0) escapedAt = performance.now();
  }
  window.addEventListener('keydown', noteEscape, true);
  panel.addEventListener('animationend', function () { panel.classList.remove('opening'); });
  function onPointerDown(event) {
    var path = event.composedPath();
    pointerHeld = path.indexOf(panelHost) >= 0;
    var onButton = path.indexOf(host) >= 0;
    // A press anywhere else closes the menu.
    if (!pointerHeld && !onButton && !panel.hidden) setOpen(false);
    // The mouse takes over from the keyboard: a control the keyboard had focused would keep its
    // ring (and a row its buttons) through a click on it. Text fields keep their focus; a slider
    // is focused again by the press, without the ring.
    var focused = pointerHeld ? panelShadow.activeElement : onButton ? shadow.activeElement : null;
    var text = focused && focused.tagName === 'INPUT' && focused.type !== 'range';
    if (focused && !text && focused.matches(':focus-visible')) focused.blur();
  }
  function onPointerUp() {
    pointerHeld = false;
    // After the click: pointerup, mouseup and click run in one task.
    if (renderPending) setTimeout(function () { if (renderPending && !panel.hidden) render(); renderPending = false; }, 0);
  }
  document.addEventListener('pointerdown', onPointerDown, true);
  document.addEventListener('pointerup', onPointerUp, true);
  document.addEventListener('pointercancel', onPointerUp, true);
  // A release outside Codex may never reach the page.
  window.addEventListener('blur', onPointerUp);

  // Returns the gear's slot in the rail column: our button goes right above it.
  function findAnchor() {
    for (var i = 0; i < ANCHOR_LABELS.length; i++) {
      var button = document.querySelector('aside.app-shell-left-panel button[aria-label="' + ANCHOR_LABELS[i] + '"]');
      if (!button) continue;
      var rect = button.getBoundingClientRect();
      if (rect.width === 0 || rect.height === 0) continue;
      var slot = button;
      while (slot.parentElement && !slot.parentElement.classList.contains('flex-col')) slot = slot.parentElement;
      if (slot.parentElement) return slot;
    }
    return null;
  }

  // Docked above the settings gear in the icon rail; floating bottom-left when the rail is hidden.
  function place() {
    matchCodex();
    var anchor = findAnchor();
    if (anchor) {
      if (host.parentNode !== anchor.parentNode || host.nextSibling !== anchor) anchor.parentNode.insertBefore(host, anchor);
      host.classList.remove('floating');
      ['position', 'left', 'bottom', 'z-index'].forEach(function (name) { host.style.removeProperty(name); });
    } else {
      if (host.parentNode !== document.body) document.body.appendChild(host);
      host.classList.add('floating');
      host.style.position = 'fixed';
      host.style.left = '12px';
      host.style.bottom = '12px';
      host.style.zIndex = '2147482000';
    }
  }

  var placeTimer = 0;
  var observer = new MutationObserver(function () {
    if (placeTimer) return;
    placeTimer = setTimeout(function () { placeTimer = 0; place(); }, 250);
  });
  observer.observe(document.body, { childList: true, subtree: true });
  window.addEventListener('resize', place);
  place();

  M.menu = {
    setVideo: videoArrived,
    setPreview: function (id, url) {
      previews[id] = url || null;
      if (previewing && previewing.asset.id === id) showPreview();
    },
    setState: function (next) {
      if (next) {
        var before = assetIds(state), after = assetIds(next);
        before.forEach(function (id) { if (after.indexOf(id) < 0) forgetAsset(id); });
        after.forEach(function (id) { if (before.indexOf(id) < 0) forgetAsset(id); });
        state = next;
        deletedId = null;
        if (pendingLoop) (state.intros || []).forEach(function (intro) { if (intro.id === pendingLoop.id) intro.loop = pendingLoop.frame; });
      }
      // A rename in progress carries on unless its asset is gone.
      if (editingId !== null && assetIds(state).indexOf(editingId) < 0) stopEditing();
      dropConfirm();
      if (menuOpen()) {
        matchCodex();
        renderSoon();
        position();
        if (state.message) showToast(state.message);
        renamedFocus = null;
      }
    },
    dispose: function () {
      observer.disconnect();
      clearTimeout(placeTimer);
      clearTimeout(closeTimer);
      clearTimeout(confirmTimer);
      clearTimeout(toastTimer);
      clearTimeout(previewTimer);
      clearTimeout(hintTimer);
      releaseVideos();
      window.removeEventListener('resize', place);
      document.removeEventListener('pointerdown', onPointerDown, true);
      window.removeEventListener('keydown', noteEscape, true);
      document.removeEventListener('pointerup', onPointerUp, true);
      document.removeEventListener('pointercancel', onPointerUp, true);
      window.removeEventListener('blur', onPointerUp);
      host.remove();
      panelHost.remove();
    }
  };
  send('menu-ready');
  return { ok: true };
})(__CONFIG__);
