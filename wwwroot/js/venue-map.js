// Leaflet maps: [data-map] shows the venue pin, [data-map-picker] lets the manager place it.
(function () {
    const tiles = "https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png";
    const attribution = '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>';
    const nominatim = "https://nominatim.openstreetmap.org/";

    // Pin made with Bootstrap Icons
    const pinIcon = L.divIcon({
        className: "map-pin",
        html: '<i class="bi bi-geo-alt-fill"></i>',
        iconSize: [32, 32],
        iconAnchor: [16, 32]
    });

    function createMap(element, lat, lng, zoom) {
        const map = L.map(element, { scrollWheelZoom: false }).setView([lat, lng], zoom);
        L.tileLayer(tiles, { maxZoom: 19, attribution: attribution }).addTo(map);
        return map;
    }

    // OpenStreetMap Nominatim: address -> place, place -> address
    function search(params) {
        const url = nominatim + "search?format=json&limit=1&countrycodes=tr&accept-language=tr&" + new URLSearchParams(params);
        return fetch(url).then(response => response.json()).then(results => results[0]);
    }

    function reverse(latlng) {
        const url = nominatim + "reverse?format=json&zoom=18&addressdetails=1&accept-language=tr&lat=" + latlng.lat + "&lon=" + latlng.lng;
        return fetch(url).then(response => response.json()).then(result => result.address);
    }

    function sameName(a, b) {
        return a.toLocaleUpperCase("tr") === b.toLocaleUpperCase("tr");
    }

    document.querySelectorAll("[data-map]").forEach(function (element) {
        const lat = parseFloat(element.dataset.lat);
        const lng = parseFloat(element.dataset.lng);
        const map = createMap(element, lat, lng, 15);
        L.marker([lat, lng], { icon: pinIcon }).addTo(map);
    });

    document.querySelectorAll("[data-map-picker]").forEach(function (element) {
        const card = element.closest(".card");
        const form = element.closest("form");
        const latInput = document.getElementById(element.dataset.latInput);
        const lngInput = document.getElementById(element.dataset.lngInput);
        const clearButton = card.querySelector("[data-map-clear]");
        const warning = card.querySelector("[data-map-warning]");
        const citySelect = form.querySelector("[name=City]");
        const districtSelect = form.querySelector("[name=District]");
        const addressInput = form.querySelector("[name=Address]");
        const hasPin = latInput.value !== "" && lngInput.value !== "";
        let marker = null;
        let pinDistrict = null;
        let fillingForm = false;

        // Start at the pin, or show the whole of Türkiye
        const map = hasPin
            ? createMap(element, parseFloat(latInput.value), parseFloat(lngInput.value), 15)
            : createMap(element, 39, 35, 6);
        map.attributionControl.addAttribution("Search &copy; OpenStreetMap");

        // The pin must be in the chosen district
        function checkDistrict() {
            const district = districtSelect.value;
            const wrong = marker !== null && pinDistrict !== null && district !== "" && !sameName(pinDistrict, district);
            warning.hidden = !wrong;
            warning.textContent = wrong ? "The pin is in " + pinDistrict + ", not in " + district + "." : "";
        }

        function setOption(select, name) {
            const option = Array.from(select.options).find(o => o.value !== "" && sameName(o.value, name));
            if (option && select.value !== option.value) {
                select.value = option.value;
                return true;
            }
            return false;
        }

        // District list is loaded after the city changes, so wait for it
        function setDistrict(name, tries) {
            if (setOption(districtSelect, name) || tries === 0) {
                fillingForm = false;
                checkDistrict();
                return;
            }
            setTimeout(function () {
                setDistrict(name, tries - 1);
            }, 100);
        }

        // Fills city, district and (optionally) the address from the pin
        function readPin(latlng, fillAddress) {
            reverse(latlng).then(function (address) {
                if (!address) {
                    return;
                }

                const city = address.province || address.state || address.city || "";
                pinDistrict = address.town || address.county || address.city_district || address.district || null;

                if (fillAddress) {
                    const quarter = address.quarter || address.neighbourhood || address.suburb;
                    const street = address.road ? address.road + (address.house_number ? " No: " + address.house_number : "") : null;
                    const text = [quarter, street].filter(Boolean).join(", ");
                    if (text !== "") {
                        addressInput.value = text;
                    }
                }

                fillingForm = true;
                if (city !== "" && setOption(citySelect, city)) {
                    citySelect.dispatchEvent(new Event("change"));
                }
                if (pinDistrict) {
                    setDistrict(pinDistrict, 20);
                } else {
                    fillingForm = false;
                    checkDistrict();
                }
            }).catch(function () { });
        }

        function savePin(latlng) {
            latInput.value = latlng.lat.toFixed(6);
            lngInput.value = latlng.lng.toFixed(6);
            clearButton.hidden = false;
        }

        function placePin(latlng) {
            if (marker) {
                marker.setLatLng(latlng);
                return;
            }
            marker = L.marker(latlng, { icon: pinIcon, draggable: true }).addTo(map);
            marker.on("dragend", function () {
                savePin(marker.getLatLng());
                readPin(marker.getLatLng(), true);
            });
        }

        if (hasPin) {
            placePin([parseFloat(latInput.value), parseFloat(lngInput.value)]);
            readPin(L.latLng(parseFloat(latInput.value), parseFloat(lngInput.value)), false);
        }
        clearButton.hidden = !hasPin;

        map.on("click", function (e) {
            placePin(e.latlng);
            savePin(e.latlng);
            readPin(e.latlng, true);
        });

        // Typed address -> move the pin (runs when the user leaves the field)
        addressInput.addEventListener("change", function () {
            const query = [addressInput.value, districtSelect.value, citySelect.value].filter(Boolean).join(", ");
            search({ q: query }).then(function (place) {
                if (!place) {
                    return;
                }
                const latlng = L.latLng(parseFloat(place.lat), parseFloat(place.lon));
                placePin(latlng);
                savePin(latlng);
                map.setView(latlng, 17);
                readPin(latlng, false);
            }).catch(function () { });
        });

        // Chosen city or district -> move the map there
        function showPlace() {
            if (fillingForm) {
                return;
            }
            checkDistrict();

            const city = citySelect.value;
            const district = districtSelect.value;
            if (city === "") {
                return;
            }

            const showCity = function () {
                search({ city: city }).then(function (place) {
                    if (place) {
                        map.setView([parseFloat(place.lat), parseFloat(place.lon)], 10);
                    }
                });
            };

            if (district === "") {
                showCity();
                return;
            }
            search({ city: city, county: district }).then(function (place) {
                if (place) {
                    map.setView([parseFloat(place.lat), parseFloat(place.lon)], 13);
                } else {
                    showCity();
                }
            }).catch(function () { });
        }

        citySelect.addEventListener("change", showPlace);
        districtSelect.addEventListener("change", showPlace);

        if (!hasPin) {
            showPlace();
        }

        clearButton.addEventListener("click", function () {
            if (marker) {
                map.removeLayer(marker);
                marker = null;
            }
            latInput.value = "";
            lngInput.value = "";
            pinDistrict = null;
            clearButton.hidden = true;
            checkDistrict();
        });
    });
})();
