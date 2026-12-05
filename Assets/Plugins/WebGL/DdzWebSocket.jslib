mergeInto(LibraryManager.library, {
  $ddzWsState: {
    nextId: 1,
    sockets: {},
    resolveMiniGameHost: function () {
      var hosts = [
        typeof wx !== "undefined" ? wx : null,
        typeof tt !== "undefined" ? tt : null,
        typeof ks !== "undefined" ? ks : null,
        typeof qq !== "undefined" ? qq : null,
        typeof bl !== "undefined" ? bl : null,
        typeof my !== "undefined" ? my : null,
        typeof qg !== "undefined" ? qg : null
      ];
      for (var i = 0; i < hosts.length; i++) {
        if (hosts[i] && typeof hosts[i].connectSocket === "function") {
          return hosts[i];
        }
      }
      return null;
    },
    invoke: function (fnPtr, sig, args) {
      if (!fnPtr) return;
      if (typeof wasmTable !== "undefined" && wasmTable && typeof wasmTable.get === "function") {
        var fn = wasmTable.get(fnPtr);
        if (typeof fn === "function") {
          fn.apply(null, args);
          return;
        }
      }
      if (typeof dynCall === "function") {
        dynCall(sig, fnPtr, args);
      }
    }
  },

  // Unified binary WebSocket bridge for all Chinese Mini-Games
  // (WeChat wx / Douyin tt / Kuaishou ks / QQ qq / Bilibili bl / Alipay my / QuickGame qg)
  // and Global WebGL2 / WASM platforms (Discord / YouTube Playables / Poki / CrazyGames / Telegram / Browser).
  DdzWs_Open__deps: ['$ddzWsState'],
  DdzWs_Open: function (urlPtr, onOpenPtr, onMessagePtr, onErrorPtr, onClosePtr) {
    var url = UTF8ToString(urlPtr);
    var id = ddzWsState.nextId++;

    var dispatchBytes = function (arrayBuffer) {
      if (!arrayBuffer) return;
      var bytes = new Uint8Array(arrayBuffer);
      if (bytes.length === 0) return;
      var buf = _malloc(bytes.length);
      HEAPU8.set(bytes, buf);
      try {
        ddzWsState.invoke(onMessagePtr, "viii", [id, buf, bytes.length]);
      } finally {
        _free(buf);
      }
    };

    var dispatchError = function (msg) {
      var text = msg || "WebSocket error";
      var len = lengthBytesUTF8(text) + 1;
      var buf = _malloc(len);
      stringToUTF8(text, buf, len);
      try {
        ddzWsState.invoke(onErrorPtr, "vii", [id, buf]);
      } finally {
        _free(buf);
      }
    };

    var mgHost = ddzWsState.resolveMiniGameHost();
    if (mgHost) {
      var task = mgHost.connectSocket({ url: url });
      ddzWsState.sockets[id] = { isMiniGame: true, open: false, task: task };

      task.onOpen(function () {
        if (ddzWsState.sockets[id]) ddzWsState.sockets[id].open = true;
        ddzWsState.invoke(onOpenPtr, "vi", [id]);
      });

      task.onMessage(function (res) {
        if (res && res.data instanceof ArrayBuffer) {
          dispatchBytes(res.data);
        }
      });

      task.onError(function (err) {
        dispatchError(err && err.errMsg ? err.errMsg : "minigame socket error");
      });

      task.onClose(function () {
        delete ddzWsState.sockets[id];
        ddzWsState.invoke(onClosePtr, "vi", [id]);
      });

      return id;
    }

    var ws = new WebSocket(url);
    ws.binaryType = "arraybuffer";
    ddzWsState.sockets[id] = { isMiniGame: false, ws: ws };

    ws.onopen = function () {
      ddzWsState.invoke(onOpenPtr, "vi", [id]);
    };

    ws.onmessage = function (ev) {
      if (ev.data instanceof ArrayBuffer) {
        dispatchBytes(ev.data);
      }
    };

    ws.onerror = function () {
      dispatchError("WebSocket error");
    };

    ws.onclose = function () {
      delete ddzWsState.sockets[id];
      ddzWsState.invoke(onClosePtr, "vi", [id]);
    };

    return id;
  },

  DdzWs_Send__deps: ['$ddzWsState'],
  DdzWs_Send: function (id, dataPtr, length) {
    var entry = ddzWsState.sockets[id];
    if (!entry) return;
    var slice = HEAPU8.slice(dataPtr, dataPtr + length);
    if (entry.isMiniGame) {
      if (!entry.open) return;
      entry.task.send({ data: slice.buffer });
    } else {
      if (entry.ws.readyState !== 1) return;
      entry.ws.send(slice);
    }
  },

  DdzWs_Close__deps: ['$ddzWsState'],
  DdzWs_Close: function (id) {
    var entry = ddzWsState.sockets[id];
    if (!entry) return;
    delete ddzWsState.sockets[id];
    try {
      if (entry.isMiniGame) {
        entry.task.close({});
      } else {
        entry.ws.close();
      }
    } catch (e) {}
  }
});
