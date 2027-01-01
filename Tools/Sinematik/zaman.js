// Filmin saati. Sahnedeki bütün zamanlar "sahne saniyesi"dir (film 20'de biter). İlk bölüm hızlı oynar: perdede 17,5 saniye sürer.
export const FILM = 20, LOOP = 12, PERDE = 17.5;
const HIZ = 0.625, A = 3, B = 5; // ilk A saniye 1,625 kat hızlı, B'de normale iner
const inis = (t) => { const u = (t - A) / (B - A); return u <= 0 ? 0 : u >= 1 ? t - (A + B) / 2 : (B - A) * (u ** 3 - u ** 4 / 2); };
/** Perde saniyesinden sahne saniyesine. */
export const sahne = (t) => t + HIZ * (t - inis(t));
/** Sahne saniyesinden perde saniyesine. */
export const perde = (s) => { let a = 0, b = s + 1; for (let i = 0; i < 50; i++) { const m = (a + b) / 2; if (sahne(m) < s) a = m; else b = m; } return (a + b) / 2; };
/** İlk ağaçların tek tek kalktığı sahne saniyeleri. Müzikte her birine bir nota düşer. */
export const ILK = Array.from({ length: 28 }, (_, i) => 0.04 + i * 0.1);
