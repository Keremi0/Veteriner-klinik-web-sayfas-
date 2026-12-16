document.addEventListener("DOMContentLoaded", () => {

    const panel = document.getElementById("mcpPanel");
    const tokenForm = document.getElementById("mcpTokenForm");

    const baglanBtn = document.getElementById("baglanBtn");
    const listeleBtn = document.getElementById("listeleBtn");
    const calistirBtn = document.getElementById("calistirBtn");

    const aracSecimi = document.getElementById("aracSecimi");
    const parametreler = document.getElementById("parametreler");

    const baglantiDurumu = document.getElementById("baglantiDurumu");
    const httpDurumu = document.getElementById("httpDurumu");
    const islemSuresi = document.getElementById("islemSuresi");
    const mcpMetodu = document.getElementById("mcpMetodu");

    const mcpIstek = document.getElementById("mcpIstek");
    const mcpSonuc = document.getElementById("mcpSonuc");

    // HTML tür ve null kontrolleri
    if (!(panel instanceof HTMLElement) ||
        !(tokenForm instanceof HTMLFormElement) ||
        !(baglanBtn instanceof HTMLButtonElement) ||
        !(listeleBtn instanceof HTMLButtonElement) ||
        !(calistirBtn instanceof HTMLButtonElement) ||
        !(aracSecimi instanceof HTMLSelectElement) ||
        !(parametreler instanceof HTMLTextAreaElement) ||
        !(baglantiDurumu instanceof HTMLElement) ||
        !(httpDurumu instanceof HTMLElement) ||
        !(islemSuresi instanceof HTMLElement) ||
        !(mcpMetodu instanceof HTMLElement) ||
        !(mcpIstek instanceof HTMLElement) ||
        !(mcpSonuc instanceof HTMLElement)) {

        return;
    }

    const mcpAdres = panel.dataset.mcpUrl || "";
    const ornekTarih = panel.dataset.ornekTarih || "";

    const protokolSurumu = "2026-07-28";

    let accessToken = "";
    let istekId = 0;
    let mesgul = false;

    /**
     * Buton durumlarını günceller.
     * @param {boolean} durum
     */
    const mesguliyetAyarla = (durum) => {

        mesgul = durum;

        baglanBtn.disabled = durum;

        listeleBtn.disabled =
            durum || !accessToken;

        calistirBtn.disabled =
            durum || !accessToken;
    };

    // Araçlara ait örnek parametreler
    const parametreleriHazirla = () => {

        let model;

        switch (aracSecimi.value) {

            case "asi_takvimi":

                model = {
                    hayvanId: 1
                };

                break;

            case "uygun_saatler":

                model = {
                    hayvanId: 1,
                    klinikId: 1,
                    hizmetId: 1,
                    veterinerId: 1,
                    tarih: ornekTarih
                };

                break;

            case "randevu_olustur":

                model = {
                    hayvanId: 1,
                    klinikId: 1,
                    hizmetId: 1,
                    veterinerId: 1,
                    tarih: ornekTarih,
                    saat: "10:00",
                    onay: false,
                    aciklama: "MCP test randevusu"
                };

                break;
        }

        parametreler.value =
            JSON.stringify(model, null, 4) || "";
    };

    /**
     * MCP sunucusundan gelen JSON veya SSE cevabını okur.
     * @param {Response} cevap
     * @param {number} id
     */
    const cevapOku = async (cevap, id) => {

        const icerikTuru =
            cevap.headers.get("content-type") || "";

        const metin = await cevap.text();

        if (!icerikTuru.includes("text/event-stream")) {

            return JSON.parse(metin);
        }

        // Server-Sent Events cevabını çözümle
        const olaylar = metin
            .replace(/\r\n/g, "\n")
            .split("\n\n");

        for (const olay of olaylar) {

            const veri = olay
                .split("\n")
                .filter(satir => satir.startsWith("data:"))
                .map(satir => satir.substring(5).trimStart())
                .join("\n");

            if (!veri) continue;

            const sonuc = JSON.parse(veri);

            if (sonuc.id === id) {
                return sonuc;
            }
        }

        throw new Error("MCP cevap verisi bulunamadı.");
    };

    /**
     * MCP protokolü üzerinden istek gönderir.
     * @param {string} metod
     * @param {Record<string, any>} parametre
     */
    const mcpCalistir = async (metod, parametre = {}) => {

        if (!accessToken) {
            throw new Error("Önce MCP sunucusuna bağlanınız.");
        }

        const id = ++istekId;

        const istek = {

            jsonrpc: "2.0",

            id: id,

            method: metod,

            params: {

                ...parametre,

                _meta: {

                    "io.modelcontextprotocol/protocolVersion":
                        protokolSurumu,

                    "io.modelcontextprotocol/clientInfo": {
                        name: "VeterinerKlinikWebClient",
                        version: "1.0.0"
                    },

                    "io.modelcontextprotocol/clientCapabilities": {}
                }
            }
        };

        mcpMetodu.textContent = metod;

        mcpIstek.textContent =
            JSON.stringify(istek, null, 4);

        const headers = new Headers({

            "Authorization": "Bearer " + accessToken,

            "Content-Type": "application/json",

            "Accept": "application/json, text/event-stream",

            "MCP-Protocol-Version": protokolSurumu,

            "Mcp-Method": metod
        });

        if (metod === "tools/call") {
            headers.set("Mcp-Name", String(parametre.name));
        }

        const baslangic = performance.now();

        const cevap = await fetch(mcpAdres, {

            method: "POST",

            headers: headers,

            credentials: "omit",

            body: JSON.stringify(istek)
        });

        httpDurumu.textContent =
            cevap.status + " " + cevap.statusText;

        httpDurumu.className = cevap.ok
            ? "fw-bold mt-2 text-success"
            : "fw-bold mt-2 text-danger";

        if (cevap.status === 401 ||
            cevap.status === 403) {

            accessToken = "";

            baglantiDurumu.textContent =
                "Yetkilendirme başarısız. Yeniden bağlanınız.";

            baglantiDurumu.className =
                "alert alert-danger";

            throw new Error("MCP erişim yetkisi geçersiz.");
        }

        if (!cevap.ok) {

            const hata = await cevap.text();

            throw new Error(hata || "MCP isteği başarısız.");
        }

        const sonuc = await cevapOku(cevap, id);

        islemSuresi.textContent =
            Math.round(performance.now() - baslangic) + " ms";

        mcpSonuc.textContent =
            JSON.stringify(sonuc, null, 4);

        return sonuc;
    };

    // MCP bağlantısı ve token oluşturma
    tokenForm.addEventListener("submit", async event => {

        event.preventDefault();

        if (mesgul) return;

        mesguliyetAyarla(true);

        accessToken = "";

        try {

            const cevap = await fetch(tokenForm.action, {

                method: "POST",

                credentials: "same-origin",

                headers: {
                    "Accept": "application/json"
                },

                body: new FormData(tokenForm)
            });

            if (!cevap.ok || cevap.redirected) {
                throw new Error("Token oluşturulamadı.");
            }

            const veri = await cevap.json();

            if (!veri.accessToken) {
                throw new Error("Erişim token'ı bulunamadı.");
            }

            accessToken = veri.accessToken;

            // Gerçek MCP araç listeleme isteği
            const sonuc = await mcpCalistir("tools/list");

            if (sonuc.error ||
                !Array.isArray(sonuc.result?.tools)) {
                throw new Error("MCP araçları alınamadı.");
            }

            baglantiDurumu.textContent =
                "MCP sunucusu aktif. " +
                sonuc.result.tools.length +
                " araç bulundu.";

            baglantiDurumu.className =
                "alert alert-success";

        } catch (error) {

            accessToken = "";

            baglantiDurumu.textContent =
                "Bağlantı başarısız.";

            baglantiDurumu.className =
                "alert alert-danger";

            mcpSonuc.textContent =
                error instanceof Error
                    ? error.message
                    : "Beklenmeyen hata.";

        } finally {

            mesguliyetAyarla(false);
        }
    });

    // MCP araçlarını listeleme
    listeleBtn.addEventListener("click", async () => {

        if (mesgul) return;

        mesguliyetAyarla(true);

        try {

            await mcpCalistir("tools/list");

        } catch (error) {

            mcpSonuc.textContent =
                error instanceof Error
                    ? error.message
                    : "İşlem başarısız.";

        } finally {

            mesguliyetAyarla(false);
        }
    });

    // MCP aracı çalıştırma
    calistirBtn.addEventListener("click", async () => {

        if (mesgul) return;

        mesguliyetAyarla(true);

        try {

            const args = JSON.parse(parametreler.value);

            if (!args ||
                typeof args !== "object" ||
                Array.isArray(args)) {

                throw new Error("Geçerli bir JSON nesnesi giriniz.");
            }

            if (aracSecimi.value === "randevu_olustur" &&
                args.onay === true) {

                if (!confirm(
                    "Veritabanına yeni randevu eklenecek. Onaylıyor musunuz?"
                )) {
                    return;
                }
            }

            await mcpCalistir("tools/call", {

                name: aracSecimi.value,

                arguments: args
            });

        } catch (error) {

            mcpSonuc.textContent =
                error instanceof Error
                    ? error.message
                    : "İşlem başarısız.";

        } finally {

            mesguliyetAyarla(false);
        }
    });

    aracSecimi.addEventListener(
        "change",
        parametreleriHazirla
    );

    parametreleriHazirla();

    mesguliyetAyarla(false);

});