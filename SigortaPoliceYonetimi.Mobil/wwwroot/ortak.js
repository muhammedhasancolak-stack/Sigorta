// Sigorta360 telefon sayfaları – ortak yardımcılar
const $ = (s) => document.querySelector(s);

// Sunucuya istek atar ve JSON yanıtı döndürür. Bağlantı yoksa ya da süre dolarsa anlaşılır hata verir.
async function istek(adres, secenekler, saniye) {
  const iptal = new AbortController();
  const sayac = setTimeout(() => iptal.abort(), saniye * 1000);
  try {
    let yanit;
    try { yanit = await fetch(adres, { ...secenekler, signal: iptal.signal }); }
    catch { throw new Error(iptal.signal.aborted
      ? "Bilgisayar zamanında yanıt vermedi. Tekrar deneyin."
      : "Bilgisayara ulaşılamadı. Telefonunuz bilgisayarla aynı Wi-Fi ağında mı?"); }
    let veri = {};
    try { veri = await yanit.json(); } catch { /* boş yanıt */ }
    if (!yanit.ok) throw new Error(veri.hata || "Bir sorun oluştu. Tekrar deneyin.");
    return veri;
  } finally { clearTimeout(sayac); }
}

const getir = (adres) => istek(adres, {}, 15);

// Fotoğraf varsa yükleme uzun sürebilir: 2 dakika beklenir
const gonder = (adres, formVerisi) =>
  istek(adres, { method: "POST", body: formVerisi }, formVerisi.has("fotograflar") ? 120 : 15);

// Telefon fotoğraflarını yüklemeden önce küçült (en uzun kenar 1600 px, JPEG).
// Tarayıcı çözemezse (ör. bazı HEIC dosyaları) fotoğraf olduğu gibi gönderilir.
async function kucult(dosya) {
  try {
    const resim = await createImageBitmap(dosya);
    const oran = Math.min(1, 1600 / Math.max(resim.width, resim.height));
    const tuval = document.createElement("canvas");
    tuval.width = Math.round(resim.width * oran);
    tuval.height = Math.round(resim.height * oran);
    tuval.getContext("2d").drawImage(resim, 0, 0, tuval.width, tuval.height);
    const blob = await new Promise((ok) => tuval.toBlob(ok, "image/jpeg", 0.85));
    return blob ? new File([blob], (dosya.name || "foto").replace(/\.\w+$/, "") + ".jpg", { type: "image/jpeg" }) : dosya;
  } catch { return dosya; }
}

// Sunucudaki sınırla aynı (Veri.EnCokFotograf)
const EN_COK_FOTOGRAF = 10;

// Fotoğraf seçici: önizleme gösterir, seçilen dosyaları dizide tutar
function fotografSecici(girdi, onizleme, liste, hataYeri) {
  girdi.addEventListener("change", async () => {
    hataYeri.textContent = "";
    for (const d of [...girdi.files]) {
      if (liste.length >= EN_COK_FOTOGRAF) {
        hataYeri.textContent = "Bir seferde en çok " + EN_COK_FOTOGRAF + " fotoğraf gönderilebilir; fazlası eklenmedi.";
        break;
      }
      const k = await kucult(d);
      liste.push(k);
      const img = document.createElement("img");
      img.src = URL.createObjectURL(k);
      img.alt = "Seçilen fotoğraf";
      onizleme.appendChild(img);
    }
    girdi.value = "";
  });
}

function tokenAl() {
  const p = location.pathname.split("/").filter(Boolean);
  return p[p.length - 1];
}
