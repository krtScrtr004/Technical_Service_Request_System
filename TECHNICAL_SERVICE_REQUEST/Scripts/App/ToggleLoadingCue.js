const overlay = document.getElementById('overlay');

// Hide overlay when page fully loads
window.addEventListener('load', () => {
    overlay.style.display = 'none';
});

window.addEventListener('beforeunload', () => {
    overlay.style.display = 'flex';
});

// Optional: also check current state on script run
if (document.readyState === 'complete') {
    overlay.style.display = 'none';
}