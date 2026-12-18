// Minimal binary WebSocket bridge for the WebGL build (see WebSocketTransport in Transports.cs).
// Messages are queued in JavaScript and pulled by C# every frame.
var HotWSocketLib = {
  $HotWSockets: { next: 1, map: {} },

  HotWSocket_Connect: function (urlPtr) {
    var url = Pointer_stringify(urlPtr);
    var id = HotWSockets.next++;
    var entry = { ws: null, queue: [], state: 0 };
    HotWSockets.map[id] = entry;
    try {
      var ws = new WebSocket(url);
      ws.binaryType = "arraybuffer";
      ws.onopen = function () { entry.state = 1; };
      ws.onmessage = function (e) {
        if (e.data instanceof ArrayBuffer) entry.queue.push(new Uint8Array(e.data));
      };
      ws.onerror = function () { entry.state = 3; };
      ws.onclose = function () { entry.state = 3; };
      entry.ws = ws;
    } catch (err) {
      entry.state = 3;
    }
    return id;
  },

  HotWSocket_State: function (id) {
    var e = HotWSockets.map[id];
    return e ? e.state : 3;
  },

  HotWSocket_Send: function (id, ptr, offset, count) {
    var e = HotWSockets.map[id];
    if (!e || e.state !== 1) return 0;
    // slice() copies the bytes out of the Emscripten heap before handing them to the browser.
    e.ws.send(HEAPU8.slice(ptr + offset, ptr + offset + count));
    return 1;
  },

  HotWSocket_PeekSize: function (id) {
    var e = HotWSockets.map[id];
    if (!e || e.queue.length === 0) return 0;
    return e.queue[0].length;
  },

  HotWSocket_Recv: function (id, ptr, max) {
    var e = HotWSockets.map[id];
    if (!e || e.queue.length === 0) return 0;
    var data = e.queue.shift();
    var n = Math.min(data.length, max);
    HEAPU8.set(data.subarray(0, n), ptr);
    return n;
  },

  HotWSocket_Close: function (id) {
    var e = HotWSockets.map[id];
    if (!e) return;
    try { if (e.ws) e.ws.close(); } catch (err) { }
    delete HotWSockets.map[id];
  }
};

autoAddDeps(HotWSocketLib, "$HotWSockets");
mergeInto(LibraryManager.library, HotWSocketLib);
