// Seamless looping with two <video> elements showing the same file. One plays; the other waits
// paused on the loop start with that frame decoded. When the playing one shows its last frame,
// the waiting one starts and the two swap in the paint where that frame would end, so the loop
// start appears on time and nothing seeks at the seam. The one swapped out goes back to the
// loop start to wait. Measured in Chromium (Edge): every seam took one normal frame interval,
// wherever the loop started, where seeking back took up to a quarter of a second.
//
// Included into splash.js and skin.js by PageScripts.Build.
//   first:   the visible video. second: a copy of it (same src), both in the page.
//   options.loopStart  seconds to loop from (a time inside the first frame of the loop)
//   options.end        when the last video frame ends, in seconds; 0 uses the duration
//   options.shouldLoop return false to let the current pass end instead (default: always loop)
//   options.onSwap     called with (from, to) after a swap, to move sound over
//   options.onEnd      called when a pass ends without looping
function seamlessLoop(first, second, options) {
  var active = first;
  var standby = second;
  var ready = false;
  var handing = false;
  var incoming = null;
  var stopped = false;
  var paused = false;
  var deltas = [];
  var lastMedia = -1;

  second.muted = true;
  second.style.opacity = '0';
  first.style.opacity = '1';

  function shouldLoop() { return !options.shouldLoop || options.shouldLoop(); }
  function end() { return options.end > 0 ? options.end : active.duration; }

  // Waits on the loop start, decoded, until it is needed.
  function park(video) {
    ready = false;
    video.pause();
    var settled = function () { if (video === standby && !stopped) ready = true; };
    if (video.readyState >= 2 && Math.abs(video.currentTime - options.loopStart) < 1e-6) { settled(); return; }
    video.addEventListener('seeked', settled, { once: true });
    video.currentTime = options.loopStart;
  }

  function handOff(now, step) {
    handing = true;
    var next = incoming = standby;
    var due = now + step * 1000 - 4;
    next.play().catch(function () {});
    requestAnimationFrame(function swap(time) {
      if (stopped) return;
      if (time < due) { requestAnimationFrame(swap); return; }
      var from = active;
      active = next;
      standby = from;
      next.style.opacity = '1';
      from.style.opacity = '0';
      lastMedia = -1;
      handing = false;
      incoming = null;
      // Paused or resumed meanwhile (Codex minimised, or the card re-created, which pauses a video
      // taken out of the page): the new active video follows that.
      if (paused) next.pause();
      else if (next.paused) next.play().catch(function () {});
      if (options.onSwap) options.onSwap(from, next);
      park(from);
    });
  }

  // The frame interval is learnt from the frames shown: the smallest recent step.
  function watch(video) {
    if (!video.requestVideoFrameCallback) return;
    video.requestVideoFrameCallback(function onFrame(now, meta) {
      if (stopped) return;
      if (video === active && !handing) {
        var t = meta.mediaTime;
        if (lastMedia >= 0 && t > lastMedia && t - lastMedia < 0.25) {
          deltas.push(t - lastMedia);
          if (deltas.length > 30) deltas.shift();
        }
        lastMedia = t;
        var step = deltas.length ? Math.min.apply(null, deltas) : 0;
        // The last frame starts one step before the end.
        if (step && ready && !paused && t + step * 1.5 >= end() && shouldLoop()) handOff(now, step);
      }
      video.requestVideoFrameCallback(onFrame);
    });
  }

  // A pass that reaches the end without a hand-off (the standby was not ready, or the loop is
  // shorter than a seek) loops by seeking, the old way, or ends.
  function onEnded(event) {
    if (stopped || event.target !== active || handing) return;
    if (!shouldLoop()) { if (options.onEnd) options.onEnd(); return; }
    active.currentTime = options.loopStart;
    active.play().catch(function () {});
  }

  [first, second].forEach(function (video) {
    video.addEventListener('ended', onEnded);
    watch(video);
  });
  if (second.readyState >= 2) park(second);
  else second.addEventListener('loadeddata', function () { if (second === standby) park(second); }, { once: true });

  return {
    active: function () { return active; },
    pause: function () { paused = true; active.pause(); if (incoming) incoming.pause(); },
    play: function () {
      paused = false;
      if (incoming) incoming.play().catch(function () {});
      return active.play();
    },
    stop: function () {
      stopped = true;
      [first, second].forEach(function (video) {
        video.removeEventListener('ended', onEnded);
        try { video.pause(); } catch (e) {}
      });
    }
  };
}
