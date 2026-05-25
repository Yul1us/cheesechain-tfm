// CheeseChain — JavaScript Interop
// Funciones llamadas desde Blazor via IJSRuntime

window.CheeseChain = (function () {
    let _tempChart = null;
    let _map = null;

    // ── Chart.js: temperatura y humedad ──────────────────────────────────────
    function renderTempChart(canvasId, labels, temps, hums, tempMin, tempMax) {
        const canvas = document.getElementById(canvasId);
        if (!canvas) return;

        if (_tempChart) {
            _tempChart.destroy();
            _tempChart = null;
        }

        const tempColors = temps.map(t =>
            (t < tempMin || t > tempMax) ? '#E24B4A' : '#639922'
        );

        const ctx = canvas.getContext('2d');
        _tempChart = new Chart(ctx, {
            data: {
                labels: labels,
                datasets: [
                    {
                        type: 'line',
                        label: 'Temperatura (°C)',
                        data: temps,
                        borderColor: '#BA7517',
                        backgroundColor: 'rgba(186,117,23,.08)',
                        tension: .35,
                        pointBackgroundColor: tempColors,
                        pointBorderColor: '#fff',
                        pointBorderWidth: 2,
                        pointRadius: 6,
                        yAxisID: 'y'
                    },
                    {
                        type: 'bar',
                        label: 'Humedad (%)',
                        data: hums,
                        backgroundColor: 'rgba(181,212,244,.55)',
                        borderColor: '#378ADD',
                        borderWidth: 1,
                        borderRadius: 4,
                        yAxisID: 'y2'
                    }
                ]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                interaction: { mode: 'index', intersect: false },
                plugins: {
                    legend: {
                        labels: { font: { size: 11 }, boxWidth: 10, padding: 10,
                                  color: '#6b7280' }
                    },
                    tooltip: {
                        callbacks: {
                            label: function(ctx) {
                                if (ctx.dataset.yAxisID === 'y') {
                                    const t = ctx.parsed.y;
                                    const ok = t >= tempMin && t <= tempMax;
                                    return `  ${t.toFixed(1)} °C ${ok ? '✓' : '⚠ fuera de rango'}`;
                                }
                                return `  ${ctx.parsed.y} %`;
                            }
                        }
                    }
                },
                scales: {
                    y: {
                        type: 'linear', position: 'left',
                        min: Math.max(0, Math.floor(tempMin) - 4),
                        max: Math.ceil(tempMax) + 4,
                        ticks: { font: { size: 10 }, color: '#6b7280',
                                 callback: v => v + '°C' },
                        grid: { color: 'rgba(0,0,0,.05)' },
                        border: { display: false }
                    },
                    y2: {
                        type: 'linear', position: 'right',
                        min: 50, max: 100,
                        ticks: { font: { size: 10 }, color: '#6b7280',
                                 callback: v => v + '%' },
                        grid: { display: false },
                        border: { display: false }
                    },
                    x: {
                        ticks: { font: { size: 10 }, color: '#6b7280', maxRotation: 0 },
                        grid: { display: false },
                        border: { display: false }
                    }
                }
            }
        });

        // Líneas de referencia de temperatura min/max
        const tempMinMaxPlugin = {
            id: 'tempBands',
            beforeDraw(chart) {
                const { ctx, chartArea, scales } = chart;
                if (!chartArea) return;
                const yMin = scales.y.getPixelForValue(tempMin);
                const yMax = scales.y.getPixelForValue(tempMax);
                ctx.save();
                ctx.fillStyle = 'rgba(163,45,45,.06)';
                ctx.fillRect(chartArea.left, chartArea.top, chartArea.width, yMax - chartArea.top);
                ctx.fillRect(chartArea.left, yMin, chartArea.width, chartArea.bottom - yMin);
                ctx.strokeStyle = 'rgba(163,45,45,.25)';
                ctx.setLineDash([4, 4]);
                ctx.lineWidth = 1;
                [yMin, yMax].forEach(y => {
                    ctx.beginPath(); ctx.moveTo(chartArea.left, y);
                    ctx.lineTo(chartArea.right, y); ctx.stroke();
                });
                ctx.restore();
            }
        };
        _tempChart.config.plugins = [tempMinMaxPlugin];
        _tempChart.update();
    }

    // ── Leaflet: mapa de ruta ─────────────────────────────────────────────────
    const _labelCheckpoint = {
        'Fabricacion':    'Fabricación',
        'SalidaFabrica':  'Salida de fábrica',
        'LlegadaHub':     'Llegada al hub',
        'SalidaHub':      'Salida del hub',
        'LlegadaComercio':'Llegada al comercio',
        'EnVenta':        'En venta'
    };

    const _colorByType = {
        'Fabricacion':    '#27500A',
        'SalidaFabrica':  '#3a6e10',
        'LlegadaHub':     '#633806',
        'SalidaHub':      '#8a4e08',
        'LlegadaComercio':'#0C447C',
        'EnVenta':        '#1a6bb5'
    };

    function renderLeafletMap(mapId, checkpoints) {
        const el = document.getElementById(mapId);
        if (!el || !checkpoints || checkpoints.length === 0) return;

        if (_map) { _map.remove(); _map = null; }

        // Usar todos los puntos — el C# ya asignó coordenadas de fallback
        // para checkpoints sin GPS real, así que nunca llegan con 0,0.
        const valid = checkpoints;

        _map = L.map(mapId, { zoomControl: true, scrollWheelZoom: false });

        L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
            attribution: '© <a href="https://openstreetmap.org">OpenStreetMap</a>',
            maxZoom: 18
        }).addTo(_map);

        const latlngs = [];

        valid.forEach((cp, i) => {
            const tipo   = cp.tipoCheckpoint;
            const label  = _labelCheckpoint[tipo] || tipo;
            const color  = cp.alertaCadenaFrio ? '#A32D2D' : (_colorByType[tipo] || '#BA7517');
            const ll     = [cp.latitud, cp.longitud];
            latlngs.push(ll);

            // Marker: número + color por tipo (rojo si hay alerta)
            const markerIcon = L.divIcon({
                html: `<div style="
                    background:${color};color:#fff;
                    width:32px;height:32px;border-radius:50%;
                    display:flex;align-items:center;justify-content:center;
                    font-size:13px;font-weight:700;
                    border:2px solid #fff;
                    box-shadow:0 2px 8px rgba(0,0,0,.35);
                ">${i + 1}</div>`,
                className: '',
                iconSize: [32, 32],
                iconAnchor: [16, 16],
                popupAnchor: [0, -18]
            });

            const alertaBanner = cp.alertaCadenaFrio
                ? `<div style="background:#FEF2F2;border:1px solid #FECACA;border-radius:4px;
                              padding:4px 8px;margin-top:6px;font-size:11px;color:#991B1B">
                       ⚠ Alerta cadena de frío
                   </div>`
                : `<div style="color:#166534;font-size:11px;margin-top:4px">✓ Cadena de frío OK</div>`;

            const ubicacion = cp.ubicacionNombre
                ? `<div style="font-size:11px;color:#6b7280;margin-top:2px">${cp.ubicacionNombre}</div>` : '';

            L.marker(ll, { icon: markerIcon })
                .addTo(_map)
                .bindPopup(`
                    <div style="font-family:system-ui;min-width:180px;padding:2px 0">
                        <div style="font-weight:700;font-size:13px;color:#111">${label}</div>
                        <div style="font-size:11px;color:#6b7280">${cp.actorNombre}</div>
                        ${ubicacion}
                        <div style="font-size:12px;margin-top:6px;display:flex;gap:8px">
                            <span>🌡 <strong>${cp.temperatura.toFixed(1)} °C</strong></span>
                            <span>💧 <strong>${cp.humedad} %</strong></span>
                        </div>
                        ${alertaBanner}
                    </div>
                `, { maxWidth: 220 });
        });

        // Polilínea de la ruta
        if (latlngs.length > 1) {
            L.polyline(latlngs, {
                color: '#BA7517', weight: 4,
                opacity: .75, dashArray: '8 5',
                lineJoin: 'round'
            }).addTo(_map);

            // Marcador de origen (estrella) y destino (bandera)
            const startIcon = L.divIcon({
                html: `<div style="font-size:18px;line-height:1;filter:drop-shadow(0 1px 3px rgba(0,0,0,.4))">🏭</div>`,
                className: '', iconSize: [20, 20], iconAnchor: [10, 10]
            });
            L.marker(latlngs[0], { icon: startIcon, zIndexOffset: -1 }).addTo(_map);
        }

        if (latlngs.length === 1) {
            _map.setView(latlngs[0], 12);
        } else {
            _map.fitBounds(L.latLngBounds(latlngs), { padding: [40, 40] });
        }
    }

    // ── Copiar al portapapeles ────────────────────────────────────────────────
    async function copyToClipboard(text) {
        try {
            await navigator.clipboard.writeText(text);
            return true;
        } catch {
            return false;
        }
    }

    // ── MetaMask interop ─────────────────────────────────────────────────────

    function isMetaMaskInstalled() {
        return typeof window.ethereum !== 'undefined' && window.ethereum.isMetaMask === true;
    }

    /** Solicita acceso y devuelve la primera cuenta, o null si se rechaza / no disponible. */
    async function getMetaMaskAccount() {
        if (!isMetaMaskInstalled()) return null;
        try {
            const accounts = await window.ethereum.request({ method: 'eth_requestAccounts' });
            return (accounts && accounts.length > 0) ? accounts[0] : null;
        } catch {
            return null;
        }
    }

    /**
     * Firma un mensaje con MetaMask usando personal_sign.
     * @param {string} address  - Cuenta que firma (0x...)
     * @param {string} message  - Texto plano a firmar
     * @returns {string|null} Firma hex, o null si el usuario cancela
     */
    async function signMessage(address, message) {
        if (!isMetaMaskInstalled()) return null;
        try {
            return await window.ethereum.request({
                method: 'personal_sign',
                params: [message, address]
            });
        } catch {
            return null;
        }
    }

    // ── Stripe.js interop ────────────────────────────────────────────────────

    let _stripe      = null;
    let _stripeCard  = null;
    let _stripeElements = null;

    /**
     * Inicializa la instancia de Stripe con la publishable key del backend.
     * Debe llamarse antes de mountStripeCard.
     */
    function initStripe(publishableKey) {
        if (!window.Stripe) {
            console.error('[CheeseChain] Stripe.js no está cargado');
            return false;
        }
        _stripe = window.Stripe(publishableKey);
        return true;
    }

    /**
     * Monta un CardElement real de Stripe en el div con el id indicado.
     * El elemento debe existir en el DOM cuando se llama a esta función.
     */
    function mountStripeCard(elementId) {
        if (!_stripe) { console.error('[CheeseChain] Stripe no inicializado'); return; }
        destroyStripeCard();   // limpiar si ya había uno

        _stripeElements = _stripe.elements();
        _stripeCard = _stripeElements.create('card', {
            style: {
                base: {
                    fontFamily: 'system-ui, -apple-system, sans-serif',
                    fontSize: '14px',
                    color: '#111827',
                    '::placeholder': { color: '#9ca3af' }
                },
                invalid: { color: '#dc2626' }
            },
            hidePostalCode: true
        });

        const el = document.getElementById(elementId);
        if (el) {
            _stripeCard.mount(el);
        } else {
            console.error('[CheeseChain] Elemento Stripe no encontrado:', elementId);
        }
    }

    /**
     * Confirma el pago con Stripe usando el clientSecret del PaymentIntent.
     * Devuelve { success: true } o { success: false, error: "mensaje" }.
     */
    async function confirmStripePayment(clientSecret) {
        if (!_stripe || !_stripeCard) {
            return { success: false, error: 'Stripe no está inicializado correctamente.' };
        }

        const result = await _stripe.confirmCardPayment(clientSecret, {
            payment_method: { card: _stripeCard }
        });

        if (result.error) {
            return { success: false, error: result.error.message };
        }
        if (result.paymentIntent && result.paymentIntent.status === 'succeeded') {
            return { success: true, error: '' };
        }
        return { success: false, error: 'El pago no se completó. Inténtalo de nuevo.' };
    }

    /**
     * Desmonta y destruye el CardElement activo (llamar al cerrar el drawer).
     */
    function destroyStripeCard() {
        if (_stripeCard) {
            try { _stripeCard.unmount(); } catch {}
            try { _stripeCard.destroy(); } catch {}
            _stripeCard = null;
        }
        _stripeElements = null;
    }

    // ── Carrusel de lotes ────────────────────────────────────────────────────

    /**
     * Desplaza el carrusel al card indicado por índice.
     * Usa scroll-snap para alinear el card correctamente.
     */
    function scrollCarouselTo(containerId, index) {
        const el = document.getElementById(containerId);
        if (!el || !el.children.length) return;
        const gap    = 12; // debe coincidir con el gap CSS
        const cardW  = el.children[0].getBoundingClientRect().width + gap;
        el.scrollTo({ left: index * cardW, behavior: 'smooth' });
    }

    return { renderTempChart, renderLeafletMap, copyToClipboard,
             isMetaMaskInstalled, getMetaMaskAccount, signMessage,
             scrollCarouselTo,
             initStripe, mountStripeCard, confirmStripePayment, destroyStripeCard };
})();
