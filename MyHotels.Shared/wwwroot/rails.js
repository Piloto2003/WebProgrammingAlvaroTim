window.myHotelsRail = {
    move(track, direction) {
        const step = Math.max(180, track.clientWidth * 0.78);
        track.scrollBy({ left: step * direction,
            behavior: matchMedia('(prefers-reduced-motion: reduce)').matches ? 'instant' : 'smooth' });
    }
};
