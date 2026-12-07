window.debrecenMap = {
    map: null,
    markersLayer: null,
    locationPicker: null,

    init: function (elementId, dotNetHelper, items) {
        if (this.map) {
            this.cancelLocationSelection();
            this.map.remove();
            this.map = null;
            this.markersLayer = null;
        }

        this.map = L.map(elementId, { zoomControl: false }).setView([47.5316, 21.6273], 14);
        L.control.zoom({ position: 'bottomright' }).addTo(this.map);

        L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
            attribution: '&copy; OpenStreetMap'
        }).addTo(this.map);

        this.markersLayer = L.layerGroup().addTo(this.map);
        this.setMarkers(dotNetHelper, items);
    },

    getCurrentLocation: function () {
        return new Promise(resolve => {
            if (!navigator.geolocation) {
                resolve(null);
                return;
            }

            const requestLocation = permissionStatus => {
                const clearPermissionOverlay = () => {
                    document.documentElement.classList.remove('location-permission-pending');
                    if (permissionStatus) {
                        permissionStatus.onchange = null;
                    }
                };

                try {
                    if (permissionStatus?.state === 'prompt') {
                        document.documentElement.classList.add('location-permission-pending');
                        permissionStatus.onchange = () => {
                            if (permissionStatus.state !== 'prompt') {
                                document.documentElement.classList.remove('location-permission-pending');
                            }
                        };
                    }

                    navigator.geolocation.getCurrentPosition(
                        position => {
                            clearPermissionOverlay();
                            resolve({
                                latitude: position.coords.latitude,
                                longitude: position.coords.longitude
                            });
                        },
                        () => {
                            clearPermissionOverlay();
                            resolve(null);
                        },
                        { enableHighAccuracy: true, timeout: 10000, maximumAge: 60000 }
                    );
                } catch {
                    clearPermissionOverlay();
                    resolve(null);
                }
            };

            if (!navigator.permissions?.query) {
                requestLocation(null);
                return;
            }

            navigator.permissions.query({ name: 'geolocation' })
                .then(requestLocation, () => requestLocation(null));
        });
    },

    pickLocation: function (dotNetHelper) {
        this.cancelLocationSelection();
        if (!this.map) {
            throw new Error('Map is not initialized.');
        }

        this.map.getContainer().style.cursor = 'crosshair';
        this.locationPicker = (event) => {
            this.locationPicker = null;
            this.map.getContainer().style.cursor = '';
            dotNetHelper.invokeMethodAsync('OnMapLocationSelected', event.latlng.lat, event.latlng.lng);
        };
        this.map.once('click', this.locationPicker);
    },

    cancelLocationSelection: function () {
        if (this.map && this.locationPicker) {
            this.map.off('click', this.locationPicker);
            this.map.getContainer().style.cursor = '';
        }
        this.locationPicker = null;
    },

    setMarkers: function (dotNetHelper, items) {
        if (!this.markersLayer) {
            throw new Error('Map markers layer is not initialized.');
        }
        this.markersLayer.clearLayers();

        items.forEach(item => {
            const isSight = item.type === 'sight';
            const markerClass = isSight ? 'spot-marker marker-sight' : 'spot-marker marker-spotting';
            const markerElement = document.createElement('div');
            markerElement.className = markerClass;
            markerElement.title = item.title ?? '';

            const image = document.createElement('img');
            image.src = isSight ? 'images/logo_feher.svg' : 'images/logo_zold.svg';
            image.alt = isSight ? 'Sight' : 'Spotting';
            image.style.width = '24px';
            image.style.height = '24px';
            image.style.objectFit = 'contain';

            const fallback = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
            fallback.setAttribute('viewBox', '0 0 24 24');
            fallback.setAttribute('width', '22');
            fallback.setAttribute('height', '22');
            fallback.setAttribute('fill', 'currentColor');
            fallback.style.display = 'none';

            const path = document.createElementNS('http://www.w3.org/2000/svg', 'path');
            path.setAttribute(
                'd',
                isSight
                    ? 'M12 2L2 7v2h20V7L12 2zm-7 9v7H3v2h18v-2h-2v-7h-2v7h-4v-7h-2v7H7v-7H5z'
                    : 'M12 2C8.13 2 5 5.13 5 9c0 5.25 7 13 7 13s7-7.75 7-13c0-3.87-3.13-7-7-7zm0 9.5a2.5 2.5 0 010-5 2.5 2.5 0 010 5z'
            );
            fallback.append(path);

            image.addEventListener('error', () => {
                image.style.display = 'none';
                fallback.style.display = 'block';
            }, { once: true });

            markerElement.append(image, fallback);

            const icon = L.divIcon({
                className: '',
                html: markerElement,
                iconSize: [40, 40],
                iconAnchor: [20, 20]
            });

            const marker = L.marker([item.latitude, item.longitude], { icon: icon });
            marker.on('click', () => {
                dotNetHelper.invokeMethodAsync('OnMarkerClicked', item.type, item.id);
            });

            marker.addTo(this.markersLayer);
        });
    },

    dispose: function () {
        if (this.map) {
            this.cancelLocationSelection();
            this.map.remove();
            this.map = null;
            this.markersLayer = null;
        }
    }
};