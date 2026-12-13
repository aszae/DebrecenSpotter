window.debrecenMap = {
    map: null,
    markersLayer: null,
    locationPicker: null,
    markerDotNetHelper: null,
    markerItems: [],

    init: function (elementId, dotNetHelper, items) {
        this.dispose();

        this.map = L.map(elementId, { zoomControl: false }).setView([47.5316, 21.6273], 14);
        L.control.zoom({ position: 'bottomright' }).addTo(this.map);

        L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
            attribution: '&copy; OpenStreetMap'
        }).addTo(this.map);

        this.markersLayer = L.layerGroup().addTo(this.map);
        this.setMarkers(dotNetHelper, items);
        requestAnimationFrame(() => this.map?.invalidateSize());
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
        this.locationPicker = event => {
            this.cancelLocationSelection();
            dotNetHelper.invokeMethodAsync('OnMapLocationSelected', event.latlng.lat, event.latlng.lng);
        };
        this.map.once('click', this.locationPicker);
        this.markersLayer.clearLayers();
    },

    cancelLocationSelection: function (restoreMarkers = true) {
        if (this.map && this.locationPicker) {
            this.map.off('click', this.locationPicker);
            this.map.getContainer().style.cursor = '';
        }
        this.locationPicker = null;
        if (restoreMarkers) {
            this.restoreMarkers();
        }
    },

    restoreMarkers: function () {
        if (this.markerDotNetHelper && this.markersLayer) {
            this.setMarkers(this.markerDotNetHelper, this.markerItems);
        }
    },

    setMarkers: function (dotNetHelper, items) {
        if (!this.map || !this.markersLayer) {
            return;
        }
        this.markerDotNetHelper = dotNetHelper;
        this.markerItems = items;
        this.markersLayer.clearLayers();
        if (this.locationPicker) {
            return;
        }

        items.forEach(item => {
            const isSight = item.type === 'sight';
            const markerElement = document.createElement('div');
            markerElement.className = isSight ? 'spot-marker marker-sight' : 'spot-marker marker-spotting';
            const markerTitle = item.title ?? '';
            markerElement.title = markerTitle.length > 40
                ? `${markerTitle.slice(0, 37).trimEnd()}...`
                : markerTitle;

            const image = document.createElement('img');
            image.src = isSight ? 'images/logo_feher.svg' : 'images/logo_zold.svg';
            image.alt = isSight ? 'Sight' : 'Spotting';
            image.style.width = '24px';
            image.style.height = '24px';
            image.style.objectFit = 'contain';

            markerElement.append(image);

            const icon = L.divIcon({
                className: '',
                html: markerElement,
                iconSize: [40, 40],
                iconAnchor: [20, 20]
            });

            const marker = L.marker([item.latitude, item.longitude], { icon: icon });
            marker.on('click', event => {
                if (this.locationPicker) {
                    L.DomEvent.stopPropagation(event);
                    this.cancelLocationSelection();
                    dotNetHelper.invokeMethodAsync('OnMapLocationSelected', event.latlng.lat, event.latlng.lng);
                    return;
                }
                dotNetHelper.invokeMethodAsync('OnMarkerClicked', item.type, item.id)
                    .catch(error => console.error('Could not open the selected map point.', error));
            });

            marker.addTo(this.markersLayer);
        });
    },

    focusMarker: function (type, id) {
        if (!this.map) {
            return false;
        }

        const item = this.markerItems.find(marker => marker.type === type && marker.id === id);
        if (!item) {
            return false;
        }

        this.map.setView([item.latitude, item.longitude], Math.max(this.map.getZoom(), 16));
        return true;
    },

    dispose: function () {
        this.cancelLocationSelection(false);
        if (this.map) {
            this.map.remove();
            this.map = null;
        }
        this.markersLayer = null;
        this.markerDotNetHelper = null;
        this.markerItems = [];
    }
};