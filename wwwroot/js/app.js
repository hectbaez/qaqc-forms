// Geolocalización: se inicia al abrir un formulario y guarda la última posición.
window.qaqcGeo = (function () {
  let watchId = null, last = null, error = null;
  return {
    start() {
      if (watchId !== null) return;
      if (!('geolocation' in navigator)) { error = 'Este navegador no soporta geolocalización.'; return; }
      watchId = navigator.geolocation.watchPosition(
        p => { error = null; last = { lat: p.coords.latitude, lng: p.coords.longitude, acc: p.coords.accuracy }; },
        e => { error = e.code === 1 ? 'Permiso de ubicación denegado. Actívalo en el navegador.' : (e.message || 'Ubicación no disponible.'); },
        { enableHighAccuracy: true, maximumAge: 5000, timeout: 20000 });
    },
    stop() { if (watchId !== null) { navigator.geolocation.clearWatch(watchId); watchId = null; } },
    last() { return last; },
    error() { return error; }
  };
})();

// Descarga de archivos de texto (exportar JSON).
window.qaqcDownload = function (name, text) {
  const a = document.createElement('a');
  a.href = URL.createObjectURL(new Blob([text], { type: 'application/json' }));
  a.download = name; document.body.appendChild(a); a.click(); a.remove();
};
