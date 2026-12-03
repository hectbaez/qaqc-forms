// Geolocalización: se inicia al abrir un formulario y guarda la última posición.
window.qaqcGeo = (function () {
  let watchId = null, last = null, error = null;
  return {
    start() {
      if (watchId !== null) return;
      if (!('geolocation' in navigator)) { error = 'unsupported'; return; }
      watchId = navigator.geolocation.watchPosition(
        p => { error = null; last = { lat: p.coords.latitude, lng: p.coords.longitude, acc: p.coords.accuracy }; },
        e => { error = e.code === 1 ? 'denied' : 'unavailable'; },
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

// Descarga de archivos binarios (Excel exportado).
window.qaqcDownloadBytes = function (name, bytes, mime) {
  const a = document.createElement('a');
  a.href = URL.createObjectURL(new Blob([bytes], { type: mime }));
  a.download = name; document.body.appendChild(a); a.click(); a.remove();
  setTimeout(() => URL.revokeObjectURL(a.href), 10000);
};
