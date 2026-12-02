// Home page sliders (Swiper): popular venues and reviews
const popularSlider = document.querySelector("[data-popular-swiper]");

if (popularSlider) {
    const slideCount = popularSlider.querySelectorAll(".swiper-slide").length;

    new Swiper(popularSlider, {
        slidesPerView: 1,
        spaceBetween: 24,
        // Loop needs more slides than are visible; with few venues it jumps back to the start instead
        loop: slideCount > 3,
        rewind: slideCount <= 3,
        navigation: {
            prevEl: "[data-popular-prev]",
            nextEl: "[data-popular-next]"
        },
        pagination: {
            el: "[data-popular-progress]",
            type: "progressbar"
        },
        breakpoints: {
            768: { slidesPerView: 2 },
            992: { slidesPerView: 3 }
        }
    });
}

// Reviews slider on the home page; phones swipe and see the next card
const reviewsSlider = document.querySelector("[data-reviews-swiper]");

if (reviewsSlider) {
    new Swiper(reviewsSlider, {
        slidesPerView: 1.12,
        spaceBetween: 12,
        navigation: {
            prevEl: "[data-reviews-prev]",
            nextEl: "[data-reviews-next]"
        },
        pagination: {
            el: "[data-reviews-progress]",
            type: "progressbar"
        },
        breakpoints: {
            768: { slidesPerView: 2, spaceBetween: 24 }
        }
    });
}
