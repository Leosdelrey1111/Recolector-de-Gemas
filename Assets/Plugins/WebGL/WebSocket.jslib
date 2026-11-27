mergeInto(LibraryManager.library, {
  WS_Connect: function(urlPtr, callbackObjPtr) {
    var url = UTF8ToString(urlPtr);
    var objName = UTF8ToString(callbackObjPtr);

    if (window._rgSocket) {
      try { window._rgSocket.close(); } catch (e) {}
      window._rgSocket = null;
    }

    try {
      var ws = new WebSocket(url);
      window._rgSocket = ws;

      ws.onopen = function() {
        SendMessage(objName, "OnWebGLOpen", "");
      };
      ws.onmessage = function(evt) {
        if (typeof evt.data === "string") {
          SendMessage(objName, "OnWebGLMessage", evt.data);
        }
      };
      ws.onerror = function() {
        SendMessage(objName, "OnWebGLError", "Error de conexion WebSocket");
      };
      ws.onclose = function() {
        SendMessage(objName, "OnWebGLClose", "");
      };
    } catch (err) {
      SendMessage(objName, "OnWebGLError", err.message || "Error WebSocket");
    }
  },

  WS_Send: function(msgPtr) {
    var msg = UTF8ToString(msgPtr);
    if (window._rgSocket && window._rgSocket.readyState === 1) {
      window._rgSocket.send(msg);
    }
  },

  WS_Close: function() {
    if (window._rgSocket) {
      try { window._rgSocket.close(); } catch (e) {}
      window._rgSocket = null;
    }
  }
});
