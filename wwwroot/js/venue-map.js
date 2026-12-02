// Google Maps: [data-map] shows the venue pin, [data-map-picker] lets the manager place it,
// [data-venue-results] shows the search results on a map.
// _GoogleMapsScript.cshtml loads Google and then calls initMaps (or showMapsUnavailable without a key).
let mapsReady = false;
let mapsFailed = false;
const mapsReadyCallbacks = [];
let geocoder = null;

// Runs the function now if Google is loaded, otherwise when it is loaded
function onMapsReady(callback) {
    if (mapsReady) {
        callback();
    } else if (!mapsFailed) {
        mapsReadyCallbacks.push(callback);
    }
}

function createMap(element, lat, lng, zoom) {
    return new google.maps.Map(element, {
        center: { lat: lat, lng: lng },
        zoom: zoom,
        // Advanced markers need a Map ID; DEMO_MAP_ID works for testing
        mapId: googleMapId || "DEMO_MAP_ID",
        gestureHandling: "cooperative",
        mapTypeControl: false,
        streetViewControl: false
    });
}

// Pin made with Bootstrap Icons
function createPinElement() {
    const pin = document.createElement("div");
    pin.className = "map-pin";
    pin.innerHTML = '<i class="bi bi-geo-alt-fill" aria-hidden="true"></i>';
    return pin;
}

// Google LatLng -> plain { lat, lng }
function toPoint(latLng) {
    return { lat: latLng.lat(), lng: latLng.lng() };
}

// Address -> place, place -> address parts (null when nothing is found).
// Turkish names so they match the city and district lists.
async function searchPlace(address) {
    try {
        const response = await geocoder.geocode({ address: address, region: "tr", language: "tr" });
        return response.results[0] || null;
    } catch (error) {
        return null;
    }
}

async function reversePlace(point) {
    try {
        const response = await geocoder.geocode({ location: point, language: "tr" });
        if (response.results.length === 0) {
            return null;
        }
        return response.results[0].address_components;
    } catch (error) {
        return null;
    }
}

// Finds one part of a Google address, for example "administrative_area_level_1"
function addressPart(parts, type) {
    const part = parts.find(function (p) {
        return p.types.includes(type);
    });
    return part ? part.long_name : null;
}

function sameName(a, b) {
    return a.toLocaleUpperCase("tr") === b.toLocaleUpperCase("tr");
}

// Called by _GoogleMapsScript.cshtml when there is no key, and by Google when the key is wrong
function showMapsUnavailable() {
    mapsFailed = true;
    document.querySelectorAll("[data-map], [data-map-picker], [data-venue-results-canvas]").forEach(function (element) {
        element.innerHTML = '<div class="map-unavailable">Map unavailable</div>';
    });
}

window.gm_authFailure = showMapsUnavailable;

// Callback of the Google script
function initMaps() {
    mapsReady = true;
    geocoder = new google.maps.Geocoder();

    document.querySelectorAll("[data-map]").forEach(initVenueMap);
    document.querySelectorAll("[data-map-picker]").forEach(initMapPicker);

    mapsReadyCallbacks.forEach(function (callback) {
        callback();
    });
}

function initVenueMap(element) {
    const lat = Number(element.dataset.lat);
    const lng = Number(element.dataset.lng);
    const map = createMap(element, lat, lng, 15);
    new google.maps.marker.AdvancedMarkerElement({
        map: map,
        position: { lat: lat, lng: lng },
        content: createPinElement()
    });
}

function initMapPicker(element) {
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
        ? createMap(element, Number(latInput.value), Number(lngInput.value), 15)
        : createMap(element, 39, 35, 6);

    // The pin must be in the chosen district
    function checkDistrict() {
        const district = districtSelect.value;
        const wrong = marker !== null && pinDistrict !== null && district !== "" && !sameName(pinDistrict, district);
        warning.hidden = !wrong;
        warning.textContent = wrong ? "The pin is in " + pinDistrict + ", not in " + district + "." : "";
    }

    function setOption(select, name) {
        const option = Array.from(select.options).find(function (o) {
            return o.value !== "" && sameName(o.value, name);
        });
        if (option) {
            if (select.value !== option.value) {
                select.value = option.value;
                refreshSelect(select);
            }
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
    async function readPin(point, fillAddress) {
        const parts = await reversePlace(point);
        if (!parts) {
            return;
        }

        const city = addressPart(parts, "administrative_area_level_1") || "";
        pinDistrict = addressPart(parts, "administrative_area_level_2");

        if (fillAddress) {
            const quarter = addressPart(parts, "administrative_area_level_4") || addressPart(parts, "neighborhood");
            const road = addressPart(parts, "route");
            const number = addressPart(parts, "street_number");
            const street = road ? road + (number ? " No: " + number : "") : null;
            const text = [quarter, street].filter(Boolean).join(", ");
            if (text !== "") {
                addressInput.value = text;
            }
        }

        fillingForm = true;
        const oldCity = citySelect.value;
        if (city !== "" && setOption(citySelect, city) && citySelect.value !== oldCity) {
            citySelect.dispatchEvent(new Event("change"));
        }
        if (pinDistrict) {
            setDistrict(pinDistrict, 20);
        } else {
            fillingForm = false;
            checkDistrict();
        }
    }

    function savePin(point) {
        latInput.value = point.lat.toFixed(6);
        lngInput.value = point.lng.toFixed(6);
        clearButton.hidden = false;
    }

    function placePin(point) {
        if (marker) {
            marker.position = point;
            return;
        }
        marker = new google.maps.marker.AdvancedMarkerElement({
            map: map,
            position: point,
            content: createPinElement(),
            gmpDraggable: true
        });
        marker.addListener("dragend", function (event) {
            const newPoint = toPoint(event.latLng);
            savePin(newPoint);
            readPin(newPoint, true);
        });
    }

    // Moves the pin to a found place and fills the form
    function usePlace(point, fillAddress) {
        placePin(point);
        savePin(point);
        map.setCenter(point);
        map.setZoom(17);
        readPin(point, fillAddress);
    }

    if (hasPin) {
        const point = { lat: Number(latInput.value), lng: Number(lngInput.value) };
        placePin(point);
        readPin(point, false);
    }
    clearButton.hidden = !hasPin;

    map.addListener("click", function (event) {
        const point = toPoint(event.latLng);
        placePin(point);
        savePin(point);
        readPin(point, true);
    });

    // Google address search above the map
    const search = new google.maps.places.PlaceAutocompleteElement({
        includedRegionCodes: ["tr"]
    });
    search.classList.add("mb-2");
    element.before(search);

    search.addEventListener("gmp-select", async function (event) {
        const place = event.placePrediction.toPlace();
        await place.fetchFields({ fields: ["location"] });
        if (place.location) {
            usePlace(toPoint(place.location), true);
        }
    });

    // Typed address -> move the pin (runs when the user leaves the field)
    addressInput.addEventListener("change", async function () {
        const query = [addressInput.value, districtSelect.value, citySelect.value, "Türkiye"].filter(Boolean).join(", ");
        const place = await searchPlace(query);
        if (place) {
            usePlace(toPoint(place.geometry.location), false);
        }
    });

    // Chosen city or district -> move the map there
    async function showPlace() {
        if (fillingForm) {
            return;
        }
        checkDistrict();

        const city = citySelect.value;
        const district = districtSelect.value;
        if (city === "") {
            return;
        }

        const address = [district, city, "Türkiye"].filter(Boolean).join(", ");
        const place = await searchPlace(address);
        if (place) {
            map.setCenter(place.geometry.location);
            map.setZoom(district !== "" ? 13 : 10);
        }
    }

    citySelect.addEventListener("change", showPlace);
    districtSelect.addEventListener("change", showPlace);

    if (!hasPin) {
        showPlace();
    }

    clearButton.addEventListener("click", function () {
        if (marker) {
            marker.map = null;
            marker = null;
        }
        latInput.value = "";
        lngInput.value = "";
        pinDistrict = null;
        clearButton.hidden = true;
        checkDistrict();
    });
}

// Search results: switch between the card grid and the list with a map
const results = document.querySelector("[data-venue-results]");

if (results) {
    const grid = results.querySelector("[data-venue-results-grid]");
    const column = results.querySelector("[data-venue-results-column]");
    const mapColumn = results.querySelector("[data-venue-results-map]");
    const canvas = results.querySelector("[data-venue-results-canvas]");
    const emptyText = results.querySelector("[data-venue-map-empty]");
    const buttons = document.querySelectorAll("[data-venue-view]");
    const mapCard = results.querySelector("[data-venue-map-card]");
    // Every venue that matches the filters, also the ones on other pages
    const pinsData = results.querySelector("[data-venue-map-pins]");
    const venues = pinsData ? JSON.parse(pinsData.textContent) : [];
    const storageKey = "venues-view";
    // Below xl the map is on top and the cards are a swipe row under it
    const smallScreen = window.matchMedia("(max-width: 1199.98px)");
    const pins = [];
    let map = null;
    let activePin = null;

    // Highlights the pin of a card
    function setActive(pin) {
        if (activePin === pin) {
            return;
        }
        if (activePin) {
            activePin.marker.content.classList.remove("is-active");
            activePin.marker.zIndex = null;
        }
        activePin = pin;
        if (pin) {
            pin.marker.content.classList.add("is-active");
            pin.marker.zIndex = 1000;
        }
    }

    // Small screens: the cards become a Swiper slider (loop) like the home page slider
    const items = Array.from(grid.children);
    let swiper = null;

    function startSwiper() {
        if (swiper !== null) {
            return;
        }

        column.classList.add("swiper");
        grid.classList.add("swiper-wrapper", "venue-card-row");
        items.forEach(function (item) {
            item.classList.add("swiper-slide");
        });

        swiper = new Swiper(column, {
            slidesPerView: "auto",
            centeredSlides: true,
            spaceBetween: 12,
            // Loop needs enough slides; with few venues it jumps back to the start instead
            loop: items.length > 3,
            rewind: items.length <= 3
        });

        // The card in the middle moves the map to its pin
        swiper.on("slideChange", function () {
            const pin = pins.find(function (p) {
                return p.index === swiper.realIndex;
            });
            if (pin && map !== null) {
                setActive(pin);
                map.panTo(pin.position);
            }
        });
    }

    function stopSwiper() {
        if (swiper === null) {
            return;
        }

        swiper.destroy(true, true);
        swiper = null;
        column.classList.remove("swiper");
        grid.classList.remove("swiper-wrapper", "venue-card-row");
        items.forEach(function (item) {
            item.classList.remove("swiper-slide");
        });
    }

    // Large screens: the clicked pin's venue card, as the small card of the swipe row, at the bottom of the map
    function showMapCard(card) {
        const copy = card.cloneNode(true);
        copy.removeAttribute("data-venue-result");

        // The photo slider needs its own id in the copy
        const carousel = copy.querySelector(".carousel");
        if (carousel) {
            const newId = carousel.id + "-map";
            copy.querySelectorAll('[data-bs-target="#' + carousel.id + '"]').forEach(function (button) {
                button.dataset.bsTarget = "#" + newId;
            });
            carousel.id = newId;
        }

        const closeButton = document.createElement("button");
        closeButton.type = "button";
        closeButton.className = "venue-map-card-close";
        closeButton.setAttribute("aria-label", "Close");
        closeButton.innerHTML = '<i class="bi bi-x" aria-hidden="true"></i>';
        closeButton.addEventListener("click", hideMapCard);

        // The close button sits on the card's top right corner, half outside the card
        const frame = document.createElement("div");
        frame.className = "venue-map-card-frame";
        frame.append(copy, closeButton);
        mapCard.replaceChildren(frame);
        mapCard.hidden = false;
    }

    function hideMapCard() {
        mapCard.hidden = true;
        mapCard.replaceChildren();
    }

    // Built the first time the map is shown, one price pin per venue
    function buildMap() {
        if (map !== null) {
            return;
        }

        if (venues.length === 0) {
            emptyText.hidden = false;
            return;
        }

        map = createMap(canvas, 39, 35, 6);
        const bounds = new google.maps.LatLngBounds();

        // Clicking the map closes the card
        map.addListener("click", hideMapCard);

        venues.forEach(function (venue) {
            const position = { lat: Number(venue.lat), lng: Number(venue.lng) };
            // The card of this venue, or null when it is on another page
            const card = grid.querySelector('[data-venue-result][data-venue-id="' + venue.id + '"]');

            const priceTag = document.createElement("div");
            priceTag.className = "venue-price-marker";
            priceTag.innerHTML = "<span>₺" + venue.price + "</span>";

            const marker = new google.maps.marker.AdvancedMarkerElement({
                map: map,
                position: position,
                content: priceTag,
                gmpClickable: true
            });

            const index = card === null ? -1 : items.findIndex(function (item) {
                return item.contains(card);
            });
            const pin = { marker: marker, position: position, index: index };
            pins.push(pin);

            marker.addEventListener("gmp-click", function () {
                setActive(pin);
                // Small screens show the card only in the row under the map
                if (swiper !== null) {
                    if (pin.index !== -1) {
                        swiper.slideToLoop(pin.index);
                    }
                } else if (card !== null) {
                    showMapCard(card);
                }
            });

            // Large screens: pointing at a card highlights its pin
            if (card !== null) {
                card.addEventListener("mouseenter", function () {
                    if (!smallScreen.matches) {
                        setActive(pin);
                    }
                });
            }

            bounds.extend(position);
        });

        if (venues.length === 1) {
            map.setCenter(pins[0].position);
            map.setZoom(13);
        } else {
            map.fitBounds(bounds, 28);
            // Do not zoom in too close when the venues are near each other
            google.maps.event.addListenerOnce(map, "idle", function () {
                if (map.getZoom() > 14) {
                    map.setZoom(14);
                }
            });
        }
    }

    // Small screens: map and card row together fill the screen under the search bar
    function fitMobileMap() {
        if (!smallScreen.matches || !results.classList.contains("is-map-view")) {
            canvas.style.height = "";
            canvas.style.minHeight = "";
            return;
        }

        const mapTop = canvas.getBoundingClientRect().top + window.scrollY;
        const gap = 24;
        const height = window.innerHeight - mapTop - grid.offsetHeight - gap - 12;
        canvas.style.minHeight = "0";
        canvas.style.height = Math.max(240, height) + "px";
    }

    // Phones change the height while scrolling (address bar), so only a new width counts
    let lastWidth = window.innerWidth;
    window.addEventListener("resize", function () {
        if (window.innerWidth !== lastWidth) {
            lastWidth = window.innerWidth;
            toggleSwiper();
            fitMobileMap();
        }
    });

    function toggleSwiper() {
        if (smallScreen.matches && results.classList.contains("is-map-view")) {
            startSwiper();
            hideMapCard();
        } else {
            stopSwiper();
        }
    }

    function showView(view) {
        const showMap = view === "map";
        results.classList.toggle("is-map-view", showMap);
        grid.classList.toggle("venue-results-list", showMap);
        column.classList.toggle("col-12", !showMap);
        column.classList.toggle("col-xl-7", showMap);
        mapColumn.hidden = !showMap;

        fitMobileMap();

        if (showMap) {
            onMapsReady(buildMap);
        }

        toggleSwiper();
    }

    // The view links reload the page (the map view lists all venues without pages).
    // The chosen view is remembered when preference cookies are allowed (cookie-consent.js).
    buttons.forEach(function (button) {
        button.addEventListener("click", function () {
            try {
                if (typeof preferencesAllowed === "function" && preferencesAllowed()) {
                    localStorage.setItem(storageKey, button.dataset.venueView);
                }
            } catch (error) {
                // Storage can be blocked, the link still works
            }
        });
    });

    const view = results.dataset.view === "map" ? "map" : "grid";
    const viewInAddress = Array.from(new URLSearchParams(location.search).keys()).some(function (key) {
        return key.toLowerCase() === "view";
    });
    let savedView = "grid";
    try {
        savedView = localStorage.getItem(storageKey) === "map" ? "map" : "grid";
    } catch (error) {
        // Storage can be blocked, the grid is shown
    }

    // Opened without a view in the address: go to the last chosen map view
    const mapLink = document.querySelector('[data-venue-view="map"]');
    if (!viewInAddress && savedView === "map" && view === "grid" && mapLink) {
        location.replace(mapLink.href);
    } else {
        showView(view);
    }
}
