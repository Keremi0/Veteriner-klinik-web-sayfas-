document.addEventListener("DOMContentLoaded", function () {

    const form = document.getElementById("randevuForm");

    if (!form) return;

    const hayvan = document.getElementById("EvcilHayvanId");
    const klinik = document.getElementById("KlinikId");
    const hizmet = document.getElementById("HizmetId");
    const veteriner = document.getElementById("VeterinerId");
    const tarih = document.getElementById("Tarih");
    const saat = document.getElementById("Saat");

    const mesaj = document.getElementById("saatMesaji");
    const buton = document.getElementById("randevuButonu");

    const ozetHizmet = document.getElementById("ozetHizmet");
    const ozetSure = document.getElementById("ozetSure");
    const ozetUcret = document.getElementById("ozetUcret");

    let hizmetVerileri = [];
    let istekNo = 0;
    let yukleniyor = false;

    function temizle(select, metin) {
        select.replaceChildren(new Option(metin, ""));
        select.disabled = true;
    }

    function mesajGoster(metin, tip = "info") {
        mesaj.className = "alert alert-" + tip;
        mesaj.textContent = metin;
    }

    function butonuGuncelle() {
        buton.disabled = yukleniyor ||
            !hayvan.value ||
            !klinik.value ||
            !hizmet.value ||
            !veteriner.value ||
            !tarih.value ||
            !saat.value;
    }

    async function veriGetir(adres, parametreler) {

        const url = new URL(adres, window.location.origin);

        Object.entries(parametreler).forEach(([key, value]) => {
            url.searchParams.set(key, value);
        });

        const response = await fetch(url, {
            headers: {
                "Accept": "application/json"
            }
        });

        if (!response.ok || response.redirected) {
            throw new Error("Sunucudan veri alınamadı.");
        }

        const veri = await response.json();

        if (!Array.isArray(veri)) {
            throw new Error("Beklenmeyen sunucu cevabı.");
        }

        return veri;
    }

    function ozetGuncelle() {

        const secilen = hizmetVerileri.find(
            h => String(h.hizmetId) === hizmet.value
        );

        ozetHizmet.textContent =
            secilen ? secilen.hizmetAdi : "Seçilmedi";

        ozetSure.textContent =
            secilen ? secilen.sureDakika + " dakika" : "—";

        ozetUcret.textContent = secilen
            ? new Intl.NumberFormat("tr-TR", {
                style: "currency",
                currency: "TRY"
            }).format(secilen.ucret)
            : "—";
    }

    async function yenile(
        seciliHizmet = "",
        seciliVeteriner = "",
        seciliSaat = "") {

        const mevcutIstek = ++istekNo;

        yukleniyor = true;

        temizle(hizmet, "Hizmet seçiniz");
        temizle(veteriner, "Veteriner seçiniz");
        temizle(saat, "Saat seçiniz");

        hizmetVerileri = [];

        ozetGuncelle();
        butonuGuncelle();

        try {

            if (!klinik.value) {
                mesajGoster("Önce klinik seçiniz.");
                return;
            }

            mesajGoster("Hizmetler yükleniyor...");

            const hizmetler = await veriGetir(
                form.dataset.hizmetUrl,
                { klinikId: klinik.value }
            );

            if (mevcutIstek !== istekNo) return;

            hizmetVerileri = hizmetler;

            hizmetler.forEach(h => {
                hizmet.add(new Option(
                    h.hizmetAdi,
                    h.hizmetId
                ));
            });

            hizmet.disabled = hizmetler.length === 0;
            hizmet.value = seciliHizmet;

            ozetGuncelle();

            if (hizmetler.length === 0) {
                mesajGoster(
                    "Bu klinikte aktif hizmet bulunamadı.",
                    "warning"
                );
                return;
            }

            if (!hizmet.value) {
                mesajGoster("Hizmet seçiniz.");
                return;
            }

            mesajGoster("Veterinerler yükleniyor...");

            const veterinerler = await veriGetir(
                form.dataset.veterinerUrl,
                {
                    klinikId: klinik.value,
                    hizmetId: hizmet.value
                }
            );

            if (mevcutIstek !== istekNo) return;

            veterinerler.forEach(v => {
                veteriner.add(new Option(
                    v.adSoyad,
                    v.veterinerId
                ));
            });

            veteriner.disabled = veterinerler.length === 0;
            veteriner.value = seciliVeteriner;

            if (veterinerler.length === 0) {
                mesajGoster(
                    "Bu hizmeti verebilen veteriner bulunamadı.",
                    "warning"
                );
                return;
            }

            if (!veteriner.value ||
                !hayvan.value ||
                !tarih.value) {

                mesajGoster(
                    "Hayvan, veteriner ve tarih bilgilerini seçiniz."
                );

                return;
            }

            mesajGoster("Uygun saatler hesaplanıyor...");

            const saatler = await veriGetir(
                form.dataset.saatUrl,
                {
                    hayvanId: hayvan.value,
                    klinikId: klinik.value,
                    hizmetId: hizmet.value,
                    veterinerId: veteriner.value,
                    tarih: tarih.value,
                    randevuId: form.dataset.randevuId || ""
                }
            );

            if (mevcutIstek !== istekNo) return;

            saatler.forEach(s => {

                const baslangic = s.baslangic.substring(11, 16);
                const bitis = s.bitis.substring(11, 16);

                saat.add(new Option(
                    baslangic + " - " + bitis,
                    baslangic
                ));
            });

            saat.disabled = saatler.length === 0;
            saat.value = seciliSaat;

            if (saatler.length === 0) {
                mesajGoster(
                    "Seçilen tarihte uygun randevu saati bulunamadı.",
                    "warning"
                );
            } else {
                mesajGoster(
                    saatler.length + " uygun saat bulundu.",
                    "success"
                );
            }

        } catch (error) {

            if (mevcutIstek !== istekNo) return;

            console.error(error);

            mesajGoster(
                "Bilgiler yüklenemedi. Seçimlerinizi kontrol ediniz.",
                "danger"
            );

        } finally {

            if (mevcutIstek === istekNo) {
                yukleniyor = false;
                butonuGuncelle();
            }
        }
    }

    klinik.addEventListener("change", () => {
        yenile();
    });

    hizmet.addEventListener("change", () => {
        yenile(hizmet.value);
    });

    veteriner.addEventListener("change", () => {
        yenile(hizmet.value, veteriner.value);
    });

    hayvan.addEventListener("change", () => {
        yenile(hizmet.value, veteriner.value);
    });

    tarih.addEventListener("change", () => {
        yenile(hizmet.value, veteriner.value);
    });

    saat.addEventListener("change", butonuGuncelle);

    // Sayfa ilk açıldığında veya doğrulama hatası oluştuğunda
    yenile(
        form.dataset.seciliHizmet,
        form.dataset.seciliVeteriner,
        form.dataset.seciliSaat
    );

});