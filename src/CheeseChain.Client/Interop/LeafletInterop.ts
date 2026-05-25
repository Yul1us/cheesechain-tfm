// LeafletInterop.ts
// Interoperabilidad TypeScript → Blazor para Leaflet Maps
// Compilar a wwwroot/js/leaflet-interop.js
// Requiere leaflet.css y leaflet.js en index.html

interface GeoPoint {
    latitud: number;
    longitud: number;
    ubicacionNombre: string;
    tipoCheckpoint: string;
    temperatura: number;
    humedad: number;
    alertaCadenaFrio: boolean;
    actorNombre: string;
    timestamp: string;
}

// Almacén de instancias de mapas (elementId → mapa Leaflet)
const maps: Record<string, any> = {};

/** Inicializa un mapa Leaflet en el elemento HTML indicado */
export function initMap(elementId: string, lat: number, lng: number, zoom: number = 8): void {
    if (maps[elementId]) {
        maps[elementId].remove();
    }
    const L = (window as any).L;
    const map = L.map(elementId).setView([lat, lng], zoom);

    L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", {
        attribution: "© OpenStreetMap contributors"
    }).addTo(map);

    maps[elementId] = map;
}

/** Dibuja la ruta completa del lote: polilínea + marcadores en cada checkpoint */
export function drawRoute(elementId: string, checkpoints: GeoPoint[]): void {
    const L = (window as any).L;
    const map = maps[elementId];
    if (!map || checkpoints.length === 0) return;

    // Limpiar capas previas (excepto el tile layer)
    map.eachLayer((layer: any) => {
        if (!layer._url) map.removeLayer(layer);
    });

    // Polilínea de la ruta
    const coords = checkpoints.map(cp => [cp.latitud, cp.longitud]);
    const polyline = L.polyline(coords, { color: "#6366f1", weight: 3 }).addTo(map);
    map.fitBounds(polyline.getBounds(), { padding: [20, 20] });

    // Marcadores en cada checkpoint
    checkpoints.forEach((cp, i) => {
        const isAlert = cp.alertaCadenaFrio;
        const color = i === 0 ? "#22c55e"             // verde: origen
                    : i === checkpoints.length - 1 ? "#3b82f6"  // azul: destino
                    : isAlert ? "#ef4444"               // rojo: alerta
                    : "#f59e0b";                        // naranja: tránsito

        const icon = L.divIcon({
            className: "",
            html: `<div style="width:14px;height:14px;border-radius:50%;background:${color};border:2px solid white;box-shadow:0 1px 3px rgba(0,0,0,.4)"></div>`,
            iconSize: [14, 14],
            iconAnchor: [7, 7]
        });

        const alertaBadge = isAlert
            ? `<span style="color:#ef4444;font-weight:bold">⚠️ ALERTA CADENA FRÍO</span><br>`
            : "";

        L.marker([cp.latitud, cp.longitud], { icon })
            .addTo(map)
            .bindPopup(`
                <strong>${cp.tipoCheckpoint}</strong><br>
                ${alertaBadge}
                📍 ${cp.ubicacionNombre}<br>
                🌡️ ${cp.temperatura.toFixed(1)} °C &nbsp; 💧 ${cp.humedad}%<br>
                👤 ${cp.actorNombre}<br>
                🕐 ${new Date(cp.timestamp).toLocaleString("es-ES")}
            `);
    });
}

/** Añade solo un marcador al mapa (para preview al registrar un checkpoint) */
export function addMarker(elementId: string, lat: number, lng: number, label: string): void {
    const L = (window as any).L;
    const map = maps[elementId];
    if (!map) return;
    L.marker([lat, lng]).addTo(map).bindPopup(label).openPopup();
}

/** Obtiene la posición GPS actual del dispositivo vía browser Geolocation API */
export function getCurrentPosition(): Promise<{ latitud: number; longitud: number }> {
    return new Promise((resolve, reject) => {
        if (!navigator.geolocation) {
            reject(new Error("Geolocalización no soportada por el navegador"));
            return;
        }
        navigator.geolocation.getCurrentPosition(
            pos => resolve({ latitud: pos.coords.latitude, longitud: pos.coords.longitude }),
            err => reject(new Error(`Error GPS: ${err.message}`)),
            { enableHighAccuracy: true, timeout: 10000 }
        );
    });
}

/** Limpia y destruye el mapa (llamar en Dispose del componente Razor) */
export function destroyMap(elementId: string): void {
    if (maps[elementId]) {
        maps[elementId].remove();
        delete maps[elementId];
    }
}
