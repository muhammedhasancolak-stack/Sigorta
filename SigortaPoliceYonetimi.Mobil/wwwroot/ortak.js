// Sigorta360 telefon sayfaları – ortak yardımcılar
const $ = (s) => document.querySelector(s);

async function gonder(adres, formVerisi) {
  const yanit = await fetch(adres, { method: "POST", body: formVerisi });
  let veri = {};
  try { veri = await yanit.json(); } catch { /* boş yanıt */ }
  if (!yanit.ok) throw new Error(veri.hata || "Bir sorun oluştu. Tekrar deneyin.");
  return veri;
}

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

// Fotoğraf seçici: önizleme gösterir, seçilen dosyaları dizide tutar
function fotografSecici(girdi, onizleme, liste) {
  girdi.addEventListener("change", async () => {
    for (const d of girdi.files) {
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
