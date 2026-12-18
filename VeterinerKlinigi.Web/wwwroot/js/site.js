// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

// Metin alanlarındaki gereksiz kenar boşluklarını temizler.
document.addEventListener("DOMContentLoaded", function () {

    const alanlar = document.querySelectorAll(
        'input[name="Ad"], input[name="AdSoyad"], ' +
        'input[name="UzmanlikAlanlari"], input[name="Telefon"], ' +
        'input[name="Input.Email"]'
    );

    alanlar.forEach(function (alan) {

        if (alan.readOnly || alan.disabled ||
            alan.type === "password" ||
            alan.hasAttribute("oninput")) {
            return;
        }

        alan.value = alan.value.trim();

        alan.addEventListener("input", function (olay) {
            if (olay.isComposing) return;

            const temiz = this.value.trimStart();

            if (this.value !== temiz) {
                this.value = temiz;
            }
        });

        alan.addEventListener("blur", function () {
            this.value = this.value.trim();
        });
    });
});
