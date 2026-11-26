(function (config) {
  // The background (an image, or a muted looping MP4), in one of two layouts:
  //   window: under the whole Codex window. The large surfaces turn transparent and one
  //           copy of Codex's page colour sits under the image, so there are no seams.
  //   card:   only inside the rounded chat card; the sidebar and top bar keep Codex's look.
  // Codex keeps its own light or dark colours. Surface selectors adapted from Terra Skin Studio (MIT).
  /* include seamless.js */
  var M = window.__overture = window.__overture || {};
  var STYLE_ID = 'overture-skin';
  var LAYER_ID = 'overture-wallpaper';
  var CARD = '[data-app-shell-surface-backing]';
  var layout = config.layout === 'window' ? 'window' : 'card';
  // Opaque layers inside the chat card area, on every page: the main surface (white in
  // light mode), the settings and browser panels, and the fades that blend scrolling
  // content into an opaque surface (they show as white bands over an image).
  var CARD_SURFACES = [
    'main[data-app-shell-main-surface]',
    '[class*="_MainContentSurface_"]',
    '[class*="_MainContentClip_"]',
    '[class~="electron:bg-surface"]',
    '[class*="bg-[var(--app-shell-panel-background"]',
    '[data-new-tab-scroll-root]',
    '[class*="bg-[image:var(--app-shell-content-fade"]',
    '[class*="footer-"]:has([data-thread-composer-backdrop])::before',
    '[class*="footer-"]:has([data-thread-composer-backdrop])::after',
    '[data-thread-scroll-footer="true"] > [class*="_background_"]',
    '[data-app-action-timeline-scroll] [class*="_background_"][class*="_fade_"]'
  ];
  var WINDOW_SURFACES = CARD_SURFACES.concat([
    'body',
    '#root',
    '[class*="_PageSurface_"]',
    '[class*="_Workspace_"]',
    '[class*="_ApplicationMenuTopBar_"]',
    '[data-app-shell-frame]',
    'aside.app-shell-left-panel',
    CARD
  ]);

  if (M.skinObserver) { M.skinObserver.disconnect(); M.skinObserver = null; }
  if (M.layerObserver) { M.layerObserver.disconnect(); M.layerObserver = null; }
  if (M.skinMedia && M.skinMediaListener) M.skinMedia.removeEventListener('change', M.skinMediaListener);
  if (M.stickyListener) { document.removeEventListener('scroll', M.stickyListener, true); M.stickyListener = null; }
  if (M.visibilityListener) { document.removeEventListener('visibilitychange', M.visibilityListener); M.visibilityListener = null; }
  // A re-run for the same background (layout or strength changed) is not its first appearance:
  // no fade, and a video goes on from where it was.
  var sameBackground = Boolean(config.background) && M.layerShown === config.background &&
    Boolean(document.getElementById(LAYER_ID));
  var resumeAt = 0;
  if (sameBackground && M.wallpaperLooper) {
    try { resumeAt = M.wallpaperLooper.active().currentTime || 0; } catch (e) {}
  }
  if (M.wallpaperLooper) { M.wallpaperLooper.stop(); M.wallpaperLooper = null; }

  // The image lives on its own layer, so the strength slider only changes that layer's
  // opacity. A custom property on <html> would restyle all of Codex on every slider step.
  // Set on the layer object itself: in card mode it may not be in the page yet.
  M.setStrength = function (value) {
    var strength = Math.max(0, Math.min(1, Number(value) || 0));
    if (M.wallpaperLayer) M.wallpaperLayer.style.opacity = String(strength);
  };

  // The background file, image or video, is sent unchanged by Codex Overture.exe into
  // window.__overtureWallpaperUrl; config.background names the file it should be.
  function releaseWallpaper() {
    if (window.__overtureWallpaperUrl) URL.revokeObjectURL(window.__overtureWallpaperUrl);
    window.__overtureWallpaperUrl = null;
    window.__overtureWallpaperKey = null;
  }

  var existing = document.getElementById(STYLE_ID);
  var oldLayer = document.getElementById(LAYER_ID);
  if (M.previousLayer) { M.previousLayer.remove(); M.previousLayer = null; }
  if (oldLayer && sameBackground && config.video && oldLayer.isConnected) {
    // A new video shows nothing until its first frame is decoded. The old layer stays where it
    // is, held in place by inline styles under a different id, until the new one has a frame.
    // Moving from the window to the chat card, the card would paint over it while the new copy
    // decodes; it is kept, unchanged, where the new layer will be: the card's own place.
    var box = oldLayer.getBoundingClientRect();
    var radius = getComputedStyle(oldLayer).borderRadius;
    var card = layout === 'card' ? document.querySelector(CARD) : null;
    if (card) {
      box = card.getBoundingClientRect();
      radius = getComputedStyle(card).borderRadius;
    }
    oldLayer.id = LAYER_ID + '-previous';
    oldLayer.style.cssText += ';position:fixed;left:' + box.left + 'px;top:' + box.top + 'px;width:' + box.width +
      'px;height:' + box.height + 'px;border-radius:' + radius + ';pointer-events:none;overflow:hidden;';
    if (card) card.insertBefore(oldLayer, card.firstChild);
    M.previousLayer = oldLayer;
  } else if (oldLayer) {
    oldLayer.remove();
  }
  M.wallpaperLayer = null;
  if (!config.background) {
    if (existing) existing.remove();
    releaseWallpaper();
    document.documentElement.style.removeProperty('--overture-base');
    M.skinApplied = true;
    return { ok: true, background: false };
  }

  var style = existing || document.createElement('style');
  style.id = STYLE_ID;
  // Sticky page headers (plugins, skills) hide content scrolling under them with an opaque
  // surface. At the top of the page nothing is under them, so they stay clear; once the
  // page scrolls they get Codex's own colour back. (backdrop-filter does not render here.)
  var STICKY = '[data-sticky]::before{background-color:transparent !important;transition:background-color .15s;}' +
    '[data-sticky][data-overture-stuck]::before{background-color:var(--overture-base) !important;}';
  // A new background fades in; animating from 0 ends on the strength opacity.
  var FADE = '@keyframes overture-wallpaper-in{from{opacity:0;}}' +
    '#' + LAYER_ID + '.fresh{animation:overture-wallpaper-in .6s ease-out;}';
  var layerLook = 'pointer-events:none;will-change:opacity;' +
    'background-position:center center;background-size:cover;background-repeat:no-repeat;';
  if (layout === 'window') {
    style.textContent =
      WINDOW_SURFACES.join(',') + '{background:transparent !important;}' +
      'html{background:var(--overture-base) !important;}' +
      // First in <body> and without z-index, so it paints under all of #root.
      '#' + LAYER_ID + '{position:fixed;inset:0;' + layerLook + '}' +
      '#root{position:relative;}' +
      // Popovers get Codex's page colour so the image does not show through them. Tooltips keep
      // their own colours: in light mode they are dark with white text.
      '[role="menu"],[role="listbox"],[role="dialog"],[data-radix-popper-content-wrapper] > div:not([role="tooltip"])' +
        '{background-color:var(--overture-base) !important;}' + STICKY + FADE;
  } else {
    style.textContent =
      CARD_SURFACES.join(',') + '{background:transparent !important;}' +
      CARD + '{overflow:hidden;}' +
      '#' + LAYER_ID + '{position:absolute;inset:0;border-radius:inherit;' + layerLook + '}' + STICKY + FADE;
  }
  if (!existing) (document.head || document.documentElement).appendChild(style);

  var layer = document.createElement('div');
  layer.id = LAYER_ID;
  layer.setAttribute('aria-hidden', 'true');
  M.wallpaperLayer = layer;
  if (!sameBackground) layer.className = 'fresh';
  layer.addEventListener('animationend', function () { layer.classList.remove('fresh'); });
  // Only a layer that showed the file counts as the same background: after a reload the first
  // run has no file yet, and the one that brings it should still fade in.
  M.layerShown = config.background;
  if (window.__overtureWallpaperKey !== config.background || !window.__overtureWallpaperUrl) {
    // After a page reload the file is gone; ask for it again. The host re-runs this script.
    M.layerShown = null;
    try { window.__overtureHost(JSON.stringify({ type: 'wallpaper-missing' })); } catch (e) {}
  } else if (config.video) {
    // Two copies take turns so the loop has no seam (seamless.js); the second waits paused.
    var copies = [0, 1].map(function () {
      var video = document.createElement('video');
      video.muted = true;
      video.playsInline = true;
      video.preload = 'auto';
      video.src = window.__overtureWallpaperUrl;
      video.style.cssText = 'position:absolute;inset:0;width:100%;height:100%;object-fit:cover;';
      layer.appendChild(video);
      return video;
    });
    if (resumeAt > 0) copies[0].currentTime = resumeAt;
    if (M.previousLayer) {
      var previous = M.previousLayer;
      var dropPrevious = function () {
        clearTimeout(previousTimer);
        previous.remove();
        if (M.previousLayer === previous) M.previousLayer = null;
      };
      var previousTimer = setTimeout(dropPrevious, 1500);
      copies[0].addEventListener(resumeAt > 0 ? 'seeked' : 'loadeddata', function () {
        requestAnimationFrame(dropPrevious);
      }, { once: true });
    }
    var looper = M.wallpaperLooper = seamlessLoop(copies[0], copies[1], { loopStart: 0, end: config.videoEnd });
    // Nothing to watch while Codex is minimised or in the tray.
    M.visibilityListener = function () {
      if (document.hidden) looper.pause();
      else looper.play().catch(function () {});
    };
    document.addEventListener('visibilitychange', M.visibilityListener);
    if (!document.hidden) looper.play().catch(function () {});
  } else {
    layer.style.backgroundImage = 'url("' + window.__overtureWallpaperUrl + '")';
  }

  // Puts the layer where the layout wants it, once Codex's app shell is up: while Codex shows
  // its own loading screen there is no chat card yet, and the image would appear too early.
  // The chat card is React's element and can be re-created when Codex changes views, so the
  // layer re-checks after DOM changes.
  function place() {
    var card = document.querySelector(CARD);
    if (layout === 'window') {
      if (card || layer.parentNode) M.shellSeen = true;
      if (M.shellSeen && document.body && layer.parentNode !== document.body) document.body.insertBefore(layer, document.body.firstChild);
      return;
    }
    if (card && layer.parentNode !== card) {
      card.insertBefore(layer, card.firstChild);
      // A video taken out of the document pauses; when Codex re-creates the card, start the
      // background again in the new one.
      if (M.wallpaperLooper && !document.hidden) M.wallpaperLooper.play().catch(function () {});
    } else if (!card && layer.parentNode) layer.remove();
  }

  function transparentColor(color) {
    return !color || color === 'transparent' || color === 'rgba(0, 0, 0, 0)';
  }

  // Reads Codex's own page colour with our rules switched off for a moment.
  function readBase() {
    style.media = 'not all';
    var color = getComputedStyle(document.body || document.documentElement).backgroundColor;
    if (transparentColor(color)) color = getComputedStyle(document.documentElement).backgroundColor;
    style.media = '';
    if (transparentColor(color)) color = matchMedia('(prefers-color-scheme: dark)').matches ? '#181818' : '#ffffff';
    return color;
  }

  var scheduled = false;
  function updateBase() {
    scheduled = false;
    var color = readBase();
    var root = document.documentElement;
    if (root.style.getPropertyValue('--overture-base') !== color) root.style.setProperty('--overture-base', color);
  }
  function schedule() {
    if (scheduled) return;
    scheduled = true;
    requestAnimationFrame(updateBase);
  }

  place();
  M.setStrength(config.strength);
  updateBase();
  // Theme switches show up on these attributes; html's style also carries our own --overture-base
  // and Codex's font sizes, so watching it would wake this up for nothing.
  M.skinObserver = new MutationObserver(schedule);
  M.skinObserver.observe(document.documentElement, { attributes: true, attributeFilter: ['class', 'data-theme', 'data-color-scheme'] });
  if (document.body) M.skinObserver.observe(document.body, { attributes: true, attributeFilter: ['class'] });
  M.skinMedia = matchMedia('(prefers-color-scheme: dark)');
  M.skinMediaListener = schedule;
  M.skinMedia.addEventListener('change', schedule);
  // Scroll events do not bubble; a capturing listener sees every scroller on every page.
  var pendingScroller = null;
  M.stickyListener = function (event) {
    var scroller = event.target;
    if (!scroller || scroller.nodeType !== 1 || pendingScroller) return;
    pendingScroller = scroller;
    requestAnimationFrame(function () {
      var stuck = pendingScroller.scrollTop > 2;
      pendingScroller.querySelectorAll('[data-sticky]').forEach(function (header) {
        if (header.hasAttribute('data-overture-stuck') !== stuck) header.toggleAttribute('data-overture-stuck', stuck);
      });
      pendingScroller = null;
    });
  };
  document.addEventListener('scroll', M.stickyListener, { capture: true, passive: true });
  if (document.body && !(layout === 'window' && layer.parentNode)) {
    var placing = false;
    M.layerObserver = new MutationObserver(function () {
      if (placing) return;
      placing = true;
      requestAnimationFrame(function () {
        placing = false;
        // A re-run of this script has replaced this layer; its own observer places the new one.
        if (M.wallpaperLayer !== layer) return;
        place();
        // In window mode the layer stays put once the shell has been seen.
        if (layout === 'window' && layer.parentNode && M.layerObserver) { M.layerObserver.disconnect(); M.layerObserver = null; }
      });
    });
    M.layerObserver.observe(document.body, { childList: true, subtree: true });
  }
  M.skinApplied = true;
  return { ok: true, background: true, video: Boolean(config.video), layout: layout };
})(__CONFIG__);
