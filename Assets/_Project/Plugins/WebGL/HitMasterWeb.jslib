// HitMaster web build helpers. Unity puts .jslib files into web builds only.
//
// 1. Pixel ratio (WebMobileTuning.cs): Unity's web player sizes the canvas with Module.devicePixelRatio when it is
//    set, else the screen's own ratio, so setting it here caps the render resolution on any page that loads the build
//    (index.html, the single-file build, an iframe).
// 2. Safari sound guard (installs itself at start-up, every browser): Unity decodes sounds with
//    AudioContext.decodeAudioData. When Safari fails one ("EncodingError: Decoding failed", now and then on iPhones),
//    Unity handles it in its error callback, but the promise Safari also returns stays unhandled, and Unity's loader
//    turns any unhandled rejection into the "An error occurred running the Unity content" popup. Here every decode
//    gets a handler, and a failed decode is retried twice (150 / 300 ms later) before that one sound gives up.
// 3. Clipboard (WebPlatform.CopyText): the browser's clipboard API. Browsers that only allow it right after a tap
//    get it on the next tap anywhere on the page.
// 4. Numbers for the performance overlay (WebPerfProbe.cs).
mergeInto(LibraryManager.library, {
  $HitMasterWebAudioGuard__postset: 'HitMasterWebAudioGuard();',
  $HitMasterWebAudioGuard: function () {
    var AC = window.AudioContext || window.webkitAudioContext;
    if (!AC || !AC.prototype.decodeAudioData || AC.prototype.decodeAudioData.webMobileGuard) return;
    var original = AC.prototype.decodeAudioData;

    function decodeOnce(ctx, data) {
      return new Promise(function (resolve, reject) {
        var p = original.call(ctx, data, resolve, reject);
        if (p && typeof p.then === 'function') p.then(null, function () {});   // the reject callback already has it
      });
    }

    var guarded = function (data, onSuccess, onError) {
      var ctx = this;
      var spare = null;
      try { spare = data.slice(0); } catch (e) {}   // decoding detaches the buffer: keep a copy for retries
      var tries = 0;
      function attempt(buffer) {
        return decodeOnce(ctx, buffer).then(null, function (err) {
          if (!spare || ++tries > 2) throw err;
          return new Promise(function (r) { setTimeout(r, 150 * tries); })
            .then(function () { return attempt(spare.slice(0)); });
        });
      }
      var result = attempt(data);
      result.then(
        function (audioBuffer) { if (onSuccess) onSuccess(audioBuffer); },
        function (err) {
          console.warn('Sound could not be decoded, it stays silent: ' + err);
          if (onError) onError(err);
        });
      return result;   // has a handler now, so it never reaches the loader's popup
    };
    guarded.webMobileGuard = true;
    AC.prototype.decodeAudioData = guarded;
  },

  // The ratio the canvas renders at now: the page's own setting (config.devicePixelRatio) if it set one, else the screen's.
  HitMasterWeb_GetDevicePixelRatio__deps: ['$HitMasterWebAudioGuard'],
  HitMasterWeb_GetDevicePixelRatio: function () {
    return Module.devicePixelRatio || window.devicePixelRatio || 1;
  },

  HitMasterWeb_SetDevicePixelRatio: function (ratio) {
    Module.devicePixelRatio = ratio;
  },

  HitMasterWeb_ScreenPixelRatio: function () {
    return window.devicePixelRatio || 1;
  },

  HitMasterWeb_CopyText: function (textPtr) {
    var text = UTF8ToString(textPtr);
    var state = window.hmClipboard || (window.hmClipboard = { copied: null, pending: null, armed: false });
    state.pending = text;

    function done(t) {
      state.copied = t;
      if (state.pending === t) state.pending = null;
    }
    // old way: select a hidden text box and copy (works on plain http pages, but only during a tap)
    function legacy(t) {
      try {
        var ta = document.createElement('textarea');
        ta.value = t;
        ta.setAttribute('readonly', '');
        ta.style.position = 'fixed';
        ta.style.opacity = '0';
        document.body.appendChild(ta);
        ta.select();
        var ok = document.execCommand('copy');
        document.body.removeChild(ta);
        if (Module['canvas']) Module['canvas'].focus();
        return ok;
      } catch (e) {
        return false;
      }
    }
    function modern() {
      return navigator.clipboard && navigator.clipboard.writeText && window.isSecureContext;
    }
    function arm() {
      if (state.armed) return;
      state.armed = true;
      var handler = function () {
        document.removeEventListener('pointerup', handler, true);
        document.removeEventListener('touchend', handler, true);
        state.armed = false;
        var t = state.pending;
        if (t === null) return;
        if (modern()) navigator.clipboard.writeText(t).then(function () { done(t); }, arm);
        else if (legacy(t)) done(t);
        else arm();
      };
      document.addEventListener('pointerup', handler, true);
      document.addEventListener('touchend', handler, true);
    }

    if (modern()) navigator.clipboard.writeText(text).then(function () { done(text); }, arm);
    else arm();
  },

  HitMasterWeb_WasCopied: function (textPtr) {
    var s = window.hmClipboard;
    return s && s.copied === UTF8ToString(textPtr) ? 1 : 0;
  },

  // Vibration (Haptics.cs): one buzz of 'a' ms, or two (a, pause, b). Browsers without it (iPhone, computers) ignore it.
  HitMasterWeb_Vibrate: function (a, pause, b) {
    try { if (navigator.vibrate) navigator.vibrate(b > 0 ? [a, pause, b] : a); } catch (e) {}
  },

  // Size of the game's memory (WebAssembly heap) in MB.
  HitMasterWeb_HeapMB: function () {
    return (HEAP8.length / 1048576) | 0;
  },

  // Which texture data the page loaded: "astc", "dxt" or "single" (set by the HitMaster page template).
  HitMasterWeb_TextureFormat: function () {
    var s = String(window.hmTextureFormat || 'unknown');
    var n = lengthBytesUTF8(s) + 1;
    var p = _malloc(n);
    stringToUTF8(s, p, n);
    return p;
  }
});
