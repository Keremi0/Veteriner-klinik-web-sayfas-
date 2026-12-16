document.addEventListener("DOMContentLoaded", () => {

    const panel = document.getElementById("apiTestPanel");

    const klinik = document.getElementById("klinikId");
    const veteriner = document.getElementById("veterinerId");
    const durum = document.getElementById("durum");
    const randevu = document.getElementById("randevuId");

    const apiAdres = document.getElementById("apiAdres");
    const durumKodu = document.getElementById("durumKodu");
    const istekSuresi = document.getElementById("istekSuresi");
    const kayitSayisi = document.getElementById("kayitSayisi");
    const jsonSonuc = document.getElementById("jsonSonuc");

    const listeleBtn = document.getElementById("listeleBtn");
    const detayBtn = document.getElementById("detayBtn");

    const test200 = document.getElementById("test200");
    const test400 = document.getElementById("test400");
    const test404 = document.getElementById("test404");

    // Tür ve null kontrolleri
    if (!(panel instanceof HTMLElement) ||
        !(klinik instanceof HTMLSelectElement) ||
        !(veteriner instanceof HTMLSelectElement) ||
        !(durum instanceof HTMLSelectElement) ||
        !(randevu instanceof HTMLInputElement) ||
        !(apiAdres instanceof HTMLElement) ||
        !(durumKodu instanceof HTMLElement) ||
        !(istekSuresi instanceof HTMLElement) ||
        !(kayitSayisi instanceof HTMLElement) ||
        !(jsonSonuc instanceof HTMLElement) ||
        !(listeleBtn instanceof HTMLButtonElement) ||
        !(detayBtn instanceof HTMLButtonElement) ||
        !(test200 instanceof HTMLButtonElement) ||
        !(test400 instanceof HTMLButtonElement) ||
        !(test404 instanceof HTMLButtonElement)) {

        return;
    }

    const temelAdres = panel.dataset.apiUrl;

    if (!temelAdres) return;

    const butonlar = [
        listeleBtn,
        detayBtn,
        test200,
        test400,
        test404
    ];

    /**
     * REST API isteği gönderir.
     * @param {string} adres
     */
    const apiCalistir = async (adres) => {

        apiAdres.textContent = adres;

        durumKodu.textContent = "Yükleniyor...";
        durumKodu.className = "fw-bold mt-2";

        istekSuresi.textContent = "—";
        kayitSayisi.textContent = "—";
        jsonSonuc.textContent = "İstek gönderiliyor...";

        butonlar.forEach(b => b.disabled = true);

        const baslangic = performance.now();

        try {

            const cevap = await fetch(adres, {

                method: "GET",

                credentials: "same-origin",

                headers: {
                    "Accept": "application/json"
                }

            });

            const metin = await cevap.text();

            const sure = Math.round(
                performance.now() - baslangic
            );

            durumKodu.textContent =
                cevap.status + " " + cevap.statusText;

            durumKodu.className = cevap.ok
                ? "fw-bold mt-2 text-success"
                : "fw-bold mt-2 text-danger";

            istekSuresi.textContent = sure + " ms";

            if (cevap.redirected) {

                jsonSonuc.textContent =
                    "İstek başka bir sayfaya yönlendirildi. " +
                    "Oturum ve erişim yetkisini kontrol ediniz.";

                return;
            }

            try {

                const veri = JSON.parse(metin);

                jsonSonuc.textContent =
                    JSON.stringify(veri, null, 4);

                kayitSayisi.textContent =
                    Array.isArray(veri)
                        ? String(veri.length)
                        : cevap.ok ? "1" : "0";

            } catch {

                jsonSonuc.textContent =
                    metin || "Sunucu boş cevap döndürdü.";
            }

        } catch (error) {

            durumKodu.textContent = "Bağlantı Hatası";

            durumKodu.className =
                "fw-bold mt-2 text-danger";

            jsonSonuc.textContent =
                error instanceof Error
                    ? error.message
                    : "API isteği başarısız.";

        } finally {

            butonlar.forEach(b => b.disabled = false);

        }
    };

    // Filtrelenmiş randevuları getir
    listeleBtn.addEventListener("click", () => {

        const parametreler = new URLSearchParams();

        if (klinik.value) {
            parametreler.set("klinikId", klinik.value);
        }

        if (veteriner.value) {
            parametreler.set(
                "veterinerId",
                veteriner.value
            );
        }

        if (durum.value !== "") {
            parametreler.set("durum", durum.value);
        }

        const sorgu = parametreler.toString();

        apiCalistir(
            temelAdres + (sorgu ? "?" + sorgu : "")
        );

    });

    // Randevu ID sorgulama
    detayBtn.addEventListener("click", () => {

        if (randevu.value === "") {

            jsonSonuc.textContent =
                "Randevu numarası giriniz.";

            return;
        }

        apiCalistir(
            temelAdres + "/" +
            encodeURIComponent(randevu.value)
        );

    });

    // HTTP 200 testi
    test200.addEventListener("click", () => {

        apiCalistir(temelAdres);

    });

    // HTTP 400 testi
    test400.addEventListener("click", () => {

        apiCalistir(temelAdres + "/0");

    });

    // HTTP 404 testi
    test404.addEventListener("click", () => {

        apiCalistir(temelAdres + "/2147483647");

    });

});