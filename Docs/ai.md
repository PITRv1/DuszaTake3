# Használt AI-modellek

---
## AI-MODELLEK
### ÁLTALÁNOS HASZNÁLAT
> **EchoGPT**
>> EchoGPT saját modell
>
> **Claude**
>> Claude Sonnet 5.5

### TESZTESETEK GENERÁLÁSÁRA

> **Claude**
>> Claude Sonnet 5.5
>
> **ChatGPT**
>> GPT-6
>
> **Gemini**
>> Google Gemini

---

## HASZNÁLATUK

---
**PETI**
- A gradiensek megírása
- Kódtisztítás (code cleanup)
- Segítségkérés olyan esetekben, amikor valamit nem tudott megoldani

**DANI**
- Kódrészletek átnézése és tesztelése
- Kérdések azzal kapcsolatban, hogy bizonyos dolgokat hogyan lehet megvalósítani Avaloniában

**MÁTÉ**
- Az IEnumerable működésének megértése, illetve annak alkalmazása a lépések kezelésére
- Tesztesetek elkészítése három AI-modell segítségével

A programnak legfeljebb 10%-a készült AI segítségével. Valójában a kód túlnyomó részét kézzel írtuk.
Amikor AI-hoz fordultunk, elsősorban javaslatokat és magyarázatokat kértünk, így nagyon kevés volt a közvetlen másolás és beillesztés (copy-paste).
Emellett a Stack Overflow-t és más hasonló weboldalakat is használtunk.

## ELLENŐRZÉS ÉS JAVÍTÁS

---
Nem igazán másoltunk be közvetlenül AI által generált kódot, legfeljebb kisebb kódrészleteket.
A legtöbb megoldást saját kezűleg írtuk meg vagy dolgoztuk át, és ellenőriztük a működésüket.

## 5 KONKRÉT ESET

---
- Gradiensek gyors generálása.
- Segítség a hierarchikusan felépített stringek kezelésében, mert az eredeti statikus rekurzív függvény hibásan működött.
- Python-alapú tesztelőprogram gyors generálása.
- Különböző tesztesetek készítése. A Gemini valamilyen okból hibás teszteseteket generált, amelyeket manuálisan ellenőriztem.
- A kód átnézése és ellenőrzése abból a szempontból, hogy a PDF-ben található specifikációnak megfelelően működik-e.

---
### Extra hasznalat
- nincs magyar billentyuzetem, szoval ai-al kellett kijavitani a vesszoket itt.