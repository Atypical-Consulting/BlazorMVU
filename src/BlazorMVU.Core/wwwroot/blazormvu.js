// Browser subscriptions for BlazorMVU (Sub.OnKeyDown, Sub.OnWindowResize, ...).
// subscribe() returns an object whose dispose() removes the listener.
export function subscribe(kind, listener) {
  const on = (target, type, handler) => {
    target.addEventListener(type, handler);
    return () => target.removeEventListener(type, handler);
  };

  let off;
  switch (kind) {
    case "keydown":
    case "keyup":
      off = on(window, kind, e => listener.invokeMethodAsync("OnString", e.key));
      break;
    case "resize": {
      const send = () => listener.invokeMethodAsync("OnNumbers", window.innerWidth, window.innerHeight);
      off = on(window, "resize", send);
      send();
      break;
    }
    case "mousemove": {
      let frame = 0, x = 0, y = 0;
      const stop = on(window, "mousemove", e => {
        x = e.clientX; y = e.clientY;
        frame ||= requestAnimationFrame(() => { frame = 0; listener.invokeMethodAsync("OnNumbers", x, y); });
      });
      off = () => { stop(); cancelAnimationFrame(frame); };
      break;
    }
    case "visibilitychange": {
      const send = () => listener.invokeMethodAsync("OnBool", !document.hidden);
      off = on(document, "visibilitychange", send);
      send();
      break;
    }
    case "online": {
      const send = () => listener.invokeMethodAsync("OnBool", navigator.onLine);
      const stopOnline = on(window, "online", send);
      const stopOffline = on(window, "offline", send);
      off = () => { stopOnline(); stopOffline(); };
      send();
      break;
    }
    default:
      throw new Error(`BlazorMVU: unknown browser subscription '${kind}'`);
  }

  return { dispose: off };
}
