mergeInto(LibraryManager.library, {
  $ddzPlatHelper: {
    allocStr: function (s) {
      var str = s || "";
      var len = lengthBytesUTF8(str) + 1;
      var buf = _malloc(len);
      stringToUTF8(str, buf, len);
      return buf;
    },
    getMiniGameApi: function () {
      if (typeof wx !== "undefined" && wx) return { tag: "wx", api: wx };
      if (typeof tt !== "undefined" && tt) return { tag: "tt", api: tt };
      if (typeof ks !== "undefined" && ks) return { tag: "ks", api: ks };
      if (typeof qq !== "undefined" && qq) return { tag: "qq", api: qq };
      if (typeof bl !== "undefined" && bl) return { tag: "bl", api: bl };
      if (typeof my !== "undefined" && my) return { tag: "my", api: my };
      if (typeof qg !== "undefined" && qg) return { tag: "qg", api: qg };
      return null;
    }
  },

  DdzPlat_DetectChannel__deps: ['$ddzPlatHelper'],
  DdzPlat_DetectChannel: function () {
    var mg = ddzPlatHelper.getMiniGameApi();
    if (mg) return ddzPlatHelper.allocStr(mg.tag);

    try {
      if (typeof window !== "undefined") {
        if (window.ytgame) return ddzPlatHelper.allocStr("youtube");
        if (window.PokiSDK) return ddzPlatHelper.allocStr("poki");
        if (window.CrazyGames) return ddzPlatHelper.allocStr("crazygames");
        if (window.Telegram && window.Telegram.WebApp) return ddzPlatHelper.allocStr("telegram");
        if (window.location && window.location.hostname && window.location.hostname.indexOf("discordsays.com") >= 0) {
          return ddzPlatHelper.allocStr("discord");
        }
      }
    } catch (e) {}

    return ddzPlatHelper.allocStr("web");
  },

  DdzPlat_ShareInvite__deps: ['$ddzPlatHelper'],
  DdzPlat_ShareInvite: function (roomCodePtr, titlePtr) {
    var roomCode = UTF8ToString(roomCodePtr);
    var title = UTF8ToString(titlePtr);
    var mg = ddzPlatHelper.getMiniGameApi();
    if (mg && typeof mg.api.shareAppMessage === "function") {
      try {
        mg.api.shareAppMessage({
          title: title + " · 房号 " + roomCode,
          query: "room=" + encodeURIComponent(roomCode)
        });
        return 1;
      } catch (e) {}
    }
    return 0;
  },

  DdzPlat_CopyText__deps: ['$ddzPlatHelper'],
  DdzPlat_CopyText: function (textPtr) {
    var text = UTF8ToString(textPtr);
    var mg = ddzPlatHelper.getMiniGameApi();
    if (mg && typeof mg.api.setClipboardData === "function") {
      try {
        mg.api.setClipboardData({ data: text });
        return;
      } catch (e) {}
    }
    try {
      if (typeof navigator !== "undefined" && navigator.clipboard && navigator.clipboard.writeText) {
        navigator.clipboard.writeText(text);
      }
    } catch (e) {}
  },

  DdzPlat_GetCapsuleRightNorm__deps: ['$ddzPlatHelper'],
  DdzPlat_GetCapsuleRightNorm: function () {
    var mg = ddzPlatHelper.getMiniGameApi();
    if (mg && typeof mg.api.getMenuButtonBoundingClientRect === "function" && typeof mg.api.getSystemInfoSync === "function") {
      try {
        var sys = mg.api.getSystemInfoSync();
        var rect = mg.api.getMenuButtonBoundingClientRect();
        if (sys && sys.screenWidth > 0 && rect && rect.left > 0) {
          var rightPad = (sys.screenWidth - rect.left + 8) / sys.screenWidth;
          if (rightPad > 0 && rightPad < 0.25) return rightPad;
        }
      } catch (e) {}
      return 0.045;
    }
    return 0.0;
  },

  DdzPlat_SaveStorage__deps: ['$ddzPlatHelper'],
  DdzPlat_SaveStorage: function (keyPtr, valPtr) {
    var key = UTF8ToString(keyPtr);
    var val = UTF8ToString(valPtr);
    var mg = ddzPlatHelper.getMiniGameApi();
    if (mg && typeof mg.api.setStorageSync === "function") {
      try { mg.api.setStorageSync(key, val); return; } catch (e) {}
    }
    try {
      if (typeof localStorage !== "undefined") localStorage.setItem(key, val);
    } catch (e) {}
  },

  DdzPlat_LoadStorage__deps: ['$ddzPlatHelper'],
  DdzPlat_LoadStorage: function (keyPtr) {
    var key = UTF8ToString(keyPtr);
    var mg = ddzPlatHelper.getMiniGameApi();
    if (mg && typeof mg.api.getStorageSync === "function") {
      try {
        var v = mg.api.getStorageSync(key);
        if (v !== undefined && v !== null) return ddzPlatHelper.allocStr(String(v));
      } catch (e) {}
    }
    try {
      if (typeof localStorage !== "undefined") {
        var lv = localStorage.getItem(key);
        if (lv !== null) return ddzPlatHelper.allocStr(lv);
      }
    } catch (e) {}
    return ddzPlatHelper.allocStr("");
  }
});
