// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
// site.js
window.addEventListener('scroll', function () {
    var header = document.querySelector('.main-header');
    if (window.scrollY > 50) {
        header.classList.add('bg-scrolled');
        // Bạn có thể thêm CSS cho .bg-scrolled để đổi màu nền đậm hơn hoặc trong suốt mờ ảo
        header.style.background = 'rgba(44, 62, 80, 0.95)'; // Ví dụ màu tối
        header.style.backdropFilter = 'blur(10px)';
    } else {
        // Trả về màu gradient gốc
        header.style.background = 'linear-gradient(135deg, #00d2ff 0%, #3a7bd5 100%)';
        header.style.backdropFilter = 'none';
    }
});