# MenuButtonSounds

Soittaa valikon UI-äänet (napin valinta ja napin painallus) automaattisesti.
Käytössä sekä **pause menussa** että **main menussa**.

---

## Lyhyesti

1. Lisää komponentti **MenuButtonSounds** paneeliin, jonka alla napit ovat (esim. `ButtonContainer`).
2. Kirjoita kenttiin äänten nimet.
3. Valmis. Kaikki paneelin alla olevat napit saavat äänet automaattisesti.

Napeille ei tarvitse lisätä mitään omaa komponenttia, eikä OnClick-listaan tarvitse lisätä riviä.

---

## Mitä äänet ovat

| Ääni | Milloin soi |
|---|---|
| **Select** | Kun valinta siirtyy napille: hiirellä (hover), nuolinäppäimillä, WASD:lla tai gamepadilla |
| **Click** | Kun nappia painetaan (hiiri, Enter/välilyönti tai gamepadin A) |

Valikon avautuessa automaattinen ensimmäinen valinta **ei** soita Select-ääntä.

---

## Asetukset Inspectorissa

### Yhteiset äänet

| Kenttä | Selitys |
|---|---|
| **Select Sound Name** | Select-äänen nimi. Tyhjä = ei ääntä |
| **Click Sound Name** | Click-äänen nimi. Tyhjä = ei ääntä |

Nimen pitää olla **täsmälleen sama** kuin AudioManagerin **UI Sounds** -listan **Audio Name**.
Isot ja pienet kirjaimet merkitsevät: `Click_Sound` ja `Click_sound` ovat eri nimiä.

### Napkohtaiset äänet (Overrides)

Käytä tätä vain, kun jokin nappi tarvitsee **eri äänen kuin muut**.

| Kenttä | Selitys |
|---|---|
| **Target** | Nappi (tai Slider/Toggle), jolle ääni määritellään |
| **Select Sound Name** | Oma Select-ääni. Tyhjä = käytetään yhteistä ääntä |
| **Click Sound Name** | Oma Click-ääni. Tyhjä = käytetään yhteistä ääntä |
| **Mute Select** | Päällä: tälle napille ei soi Select-ääntä lainkaan |
| **Mute Click** | Päällä: tälle napille ei soi Click-ääntä lainkaan |

### Asetukset

| Kenttä | Selitys |
|---|---|
| **Ignore Selection After Enable** | Kuinka kauan (sekuntia) valikon avaamisen jälkeen valinnat jätetään äänettömiksi. Oletus 0,15 on hyvä |

---

## Miten säädän yhden napin äänen erikseen

1. Valitse paneeli, jossa **MenuButtonSounds** on.
2. Kasvata **Overrides**-listan **Size** yhdellä (tai paina listan `+`).
3. Raahaa **Target**-kenttään nappi, jota haluat muuttaa.
4. Valitse, mitä haluat tehdä:

| Haluan... | Tee näin |
|---|---|
| Napille oma Click-ääni | Kirjoita nimi kenttään **Click Sound Name**. Jätä Select tyhjäksi |
| Napille oma Select-ääni | Kirjoita nimi kenttään **Select Sound Name**. Jätä Click tyhjäksi |
| Napille ei Click-ääntä | Laita **Mute Click** päälle |
| Napille ei Select-ääntä | Laita **Mute Select** päälle |
| Napille ei mitään ääntä | Laita **Mute Select** ja **Mute Click** päälle |

Jos jätät kentän tyhjäksi eikä Mute ole päällä, nappi käyttää paneelin yhteistä ääntä.

### Esimerkki

Quit-napille oma Click-ääni, muut äänet pysyvät yhteisinä:

- Target: `QuitGameButton`
- Click Sound Name: `Quit_Sound`
- Select Sound Name: (tyhjä)
- Mute Select ja Mute Click: pois päältä

---

## Uuden äänen lisääminen

1. Valitse **AudioManager** (prefab tai scenessä).
2. Avaa **UI Sounds** -lista ja lisää uusi rivi.
3. Anna sille **Audio Name** (esim. `Quit_Sound`), raahaa AudioClip **Clips**-listaan ja valitse **Mixer Group**: `UI`.
4. Kirjoita sama nimi MenuButtonSoundsin kenttään.

---

## Jos ääni ei kuulu

1. Avaa **Console**. Jos siellä on varoitus `AudioManager: Ääntä '...' ei löytynyt`, nimi on kirjoitettu eri tavalla kuin AudioManagerissa (tarkista isot ja pienet kirjaimet).
2. Onko äänelle lisätty AudioClip AudioManagerin listaan?
3. Onko scenessä **AudioManager**? Ilman sitä mitään ei soi.
4. Onko napin kohdalla **Mute** päällä Overrides-listassa?
5. Onko nappi **MenuButtonSounds-paneelin alla** hierarkiassa? Komponentti reagoi vain omaan paneeliinsa kuuluviin nappeihin.

---

## Hyvä tietää

- **Yksi UI-ääni kerrallaan.** AudioManager käyttää UI-äänille yhtä AudioSourcea, joten uusi ääni katkaisee edellisen. Pidä äänet lyhyinä.
- **Napit lisätty ajon aikana koodilla** eivät saa Click-ääntä, ennen kuin paneeli kytketään pois ja takaisin päälle. Editorissa lisätyille napeille tämä ei koske.
- **Pause menussa** äänet soivat vaikka peli on pysäytetty, koska PauseMenu pitää UI-äänilähteen käynnissä.
- **Main menu -scene** muuttuu, kun komponentti lisätään sinne. Pushaa muutos heti ja varmista, ettei muut muokkaa samaa scenea samaan aikaan.
- **AudioTrigger** on tarkoitettu SFX-äänille (esim. ruukun hajoaminen). UI-äänille käytetään MenuButtonSoundsia, eikä samalle napille kannata laittaa molempia, koska ääni soisi kahdesti.

---

## Liittyvät tiedostot

| Tiedosto | Rooli |
|---|---|
| `MenuButtonSounds.cs` | Tämä komponentti |
| `AudioManager.cs` | Soittaa äänen (`PlayUI`) |
| `MenuButtonHover.cs` | Siirtää valinnan napille hiiren viedessä sen päälle |
| `MenuSelectionKeeper.cs` | Pitää valinnan voimassa, kun klikataan tyhjään |
