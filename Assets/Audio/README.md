
UI:

Original name: UI Button Click Snap
Maker: el_boss
Our name: ClickSound
Attribution text: UI Button Click Snap by el_boss -- https://freesound.org/s/677860/ -- License: Creative Commons 0

Original name: UI_Sound_Submit_1
Maker: joseegn
Our name: SelectSound
Attribution text: UI_Sound_Submit_1 by joseegn -- https://freesound.org/s/756269/ -- License: Attribution 4.0(---Tämän tilanne pitää tehdä oma---)

Original name: Thud Sound Effect
Maker: DRAGON STUDIO
Our name: SelectSound or something else
Attribution text: No example, free to use commercial and Personal. https://pixabay.com/sound-effects/film-special-effects-thud-sound-effect-405470/

Original name: Thud Impact Sound SFX
Maker: Virtual_Vibes
Our name: SelectSound or something else
Attribution text: No example, free to use commercial and Personal.
https://pixabay.com/sound-effects/film-special-effects-thud-impact-sound-sfx-379990/

Footsteps::

Original name: FX_005_footstep_stone_l.wav
Maker: d00121058
Our name: sfx_step_rock_03
Attribution text: FX_005_footstep_stone_l.wav by d00121058 -- https://freesound.org/s/390764/ -- License: Creative Commons 0

Original name: Footstep on Stone 4
Maker: sgossner
Our name: sfx_step_rock_01
Attribution text: Footstep on Stone 4 by sgossner -- https://freesound.org/s/197781/ -- License: Creative Commons 0

Original name: Foot_Stone1.wav
Maker: mitchanary
Our name: sfx_step_rock_02
Attribution text: Foot_Stone1.wav by mitchanary -- https://freesound.org/s/505135/ -- License: Creative Commons 0


# Audiojärjestelmän käyttöohje

Tämä ohje kertoo, miten pelin äänet lisätään ja otetaan käyttöön. Lue kohta 1 ensin, se pätee kaikkeen muuhun.

---

## 1. Kolme perussääntöä

1. **Kaikki äänet lisätään AudioManager-prefabiin.** Tuplaklikkaa prefab auki Project-ikkunassa. Älä koskaan muokkaa AudioManageria scenen sisältä.
2. **Apply All -nappia ei paineta.** Kun muokkaat prefabia suoraan, muutokset leviävät kaikkiin sceneihin itsestään.
3. **Objektille ei laiteta omaa Audio Sourcea.** Ääni soitetaan AudioManagerin kautta **nimellä**. Silloin ääni kulkee mixerin läpi ja äänenvoimakkuussäätimet toimivat.

### Miksi näin?

AudioManager säilyy scenestä toiseen. Peli käyttää aina **sitä AudioManageria, joka syntyy ensimmäisessä scenessä** (päävalikossa). Kun myöhemmin ladataan scene, jossa on oma AudioManager-kopio, kopio tuhoaa itsensä heti. Jos ääni on lisätty vain sen kopioon, se katoaa. Kun ääni on prefabissa, jokainen kopio saa sen automaattisesti.

---

## 2. Mitä kansiossa on

| Tiedosto | Tehtävä |
|---|---|
| **AudioManager** | Koko äänijärjestelmän ydin. Pitää äänet listoissa ja soittaa ne. |
| **AudioEntry** | Yhden äänen asetukset. AudioManagerin listat käyttävät sitä. **Älä poista.** |
| **StateSound** | Soittaa äänen animaattorin tilasta. |
| **AudioTrigger** | Soittaa äänen objektilta ilman koodia. |
| **MenuButtonHover** | Päävalikon nappien valinta ja click-äänet. |

---

## 3. Uuden äänen lisääminen

1. Tuplaklikkaa **AudioManager-prefab** auki.
2. Valitse oikea lista:

| Lista | Mihin |
|---|---|
| **Music** | Musiikit |
| **UI Sound Effects** | Valikon ja käyttöliittymän äänet |
| **Sound Effects** | Tehosteet (hyppy, askeleet, ruukun räsähdys) |
| **Ambient** | Ympäristöäänet (tuuli, linnut) |

3. Kasvata listan kokoa yhdellä (numero listan otsikon vieressä).
4. Täytä rivi:

| Kenttä | Mitä siihen laitetaan |
|---|---|
| **Audio Name** | Äänen nimi. Tällä nimellä ääni pyydetään, esim. `PotBreak`. |
| **Mixer Group** | Oikea ryhmä: Music, SFX, UI tai Ambient |
| **Clips** | Yksi tai useampi äänitiedosto. Useasta valitaan satunnainen. |
| **Volume** | Äänenvoimakkuus (0–1) |
| **Pitch** | Äänen korkeus. 1 = alkuperäinen. |
| **Loop** | Päälle vain, jos ääni toistuu jatkuvasti (musiikki, ambient) |
| **Spatial Blend** | 0 = tavallinen ääni, 1 = 3D-ääni, joka kuuluu objektin paikasta |
| **Min / Max Distance** | 3D-äänen kuuluvuusalue (vain jos Spatial Blend > 0) |

5. Poistu prefabista nuolella hierarkian vasemmasta yläkulmasta.

**Nimeä äänet selkeästi ja kirjoita nimi aina täsmälleen samoin.** Isot ja pienet kirjaimet merkitsevät: `PotBreak` ja `potbreak` ovat eri nimiä.

---

## 4. Musiikki scenelle (automaattinen)

Musiikki vaihtuu itsestään, kun scene latautuu. Mitään ei lisätä sceneen.

1. Lisää biisi prefabin **Music**-listaan (kohta 3). Laita **Loop** päälle.
2. Avaa prefabissa **Scene Music** -lista ja kasvata sitä yhdellä.
3. Täytä:
   - **Scene Name**: scenen nimi täsmälleen samoin kuin Project-ikkunassa
   - **Music Name**: biisin Audio Name

Jos scene ei ole listassa, edellinen biisi jatkaa soimista.

---

## 5. Ympäristöäänet scenelle (automaattinen)

Toimii samalla tavalla kuin musiikki.

1. Lisää ääni prefabin **Ambient**-listaan. Laita **Loop** päälle.
2. Avaa prefabissa **Scene Ambient** -lista ja kasvata sitä yhdellä.
3. Täytä **Scene Name**.
4. Kasvata **Ambient Names** -listaa yhdellä per ääni ja kirjoita nimi, esim. `Wind`.

Säännöt:

- Jos scene on listassa, ambientit, joita sen listassa ei ole, **pysäytetään**. Listatut käynnistetään, ja jo soivaa ei käynnistetä uudelleen.
- **Tyhjä Ambient Names -lista pysäyttää kaikki ambientit**, esim. sisätiloissa.
- Jos scene ei ole listassa lainkaan, ambientit jatkavat entisellään.

---

## 6. Ääni animaation tilaan (StateSound)

Esim. hyppy, laskeutuminen, lentäminen.

1. Lisää ääni prefabin **Sound Effects** -listaan (kohta 3).
2. Avaa **Animator**-ikkuna ja valitse tila (kuutio).
3. Inspectorissa: **Add Behaviour > StateSound**.
4. Valitse **Mode**:

**OneShot** (soi kerran, kun tilaan siirrytään)

- Kirjoita **Audio Name** -kenttään äänen nimi Sound Effects -listasta.

**LoopWhileInState** (soi, kunnes tilasta poistutaan)

- Tämä tila **ei käytä AudioManagerin listaa**. Äänet määritetään suoraan StateSoundissa.
- Täytä **Loop Clips** ja **Loop Mixer Group**. Jos Mixer Group jää tyhjäksi, ääni ei kulje mixerin läpi eikä äänenvoimakkuussäätimet vaikuta siihen.
- Säädä tarvittaessa **Loop Volume**, **Loop Spatial Blend** (1 = 3D) sekä **Min** ja **Max Distance**.

---

## 7. Ääni objektille ilman animaatiota (AudioTrigger)

Esim. ruukun räsähdys, oven narina, noukittava esine.

1. Lisää ääni prefabin oikeaan listaan (yleensä **Sound Effects**).
2. Valitse scenessä objekti. **Add Component > AudioTrigger**.
3. Täytä:

| Kenttä | Mitä |
|---|---|
| **Sound Type** | SFX, Ambient, UI tai Music |
| **Sound Name** | Äänen nimi täsmälleen samoin kuin listassa |
| **Play When** | Milloin ääni soi (ks. alla) |
| **Only For Tag** | Valinnainen. Ääni soi vain tällä tagilla varustetulle objektille, esim. `Player`. |
| **Play Only Once** | Päällä: ääni soi vain kerran |

**Play When:**

| Valinta | Milloin ääni soi | Vaatii |
|---|---|---|
| **Manually** | Vain kun `Play()` kutsutaan | Esim. Animation Event |
| **OnStart** | Kun objekti herää scenessä | - |
| **OnCollision** | Törmäyksessä | Collider ja Rigidbody |
| **OnTriggerEnter** | Kun joku kulkee alueen sisään | Collider, jossa **Is Trigger** päällä |

**Äänen liittäminen animaation kohtaan:** jätä Play When arvoon **Manually**. Lisää animaatioon **Animation Event**, joka kutsuu funktiota `Play`. AudioTriggerin pitää olla samalla objektilla kuin Animator.

---

## 8. Äänen soittaminen koodista

Jos ääni soitetaan omasta skriptistä, kutsu AudioManageria nimellä:

| Mitä | Koodi |
|---|---|
| Tehoste | `AudioManager.Instance.PlaySFX("Jump");` |
| Tehoste tietystä paikasta (3D) | `AudioManager.Instance.PlaySFXAtPosition("Explosion", transform.position);` |
| Tehoste, joka seuraa objektia | `AudioManager.Instance.PlaySFXAttached("Engine", transform);` |
| UI-ääni | `AudioManager.Instance.PlayUI("UIConfirm");` |
| Ympäristöääni | `AudioManager.Instance.PlayAmbient("Wind");` |
| Ympäristöäänen lopetus | `AudioManager.Instance.StopAmbient("Wind");` |
| Musiikki | `AudioManager.Instance.PlayMusic("Nimi");` |
| Musiikin pehmeä aloitus / lopetus | `FadeInMusic("Nimi");` / `FadeOutMusic();` |
| Kaikki tehosteet pois | `AudioManager.Instance.StopAllSFX();` |
| Kaikki ambientit pois | `AudioManager.Instance.StopAllAmbient();` |

Äänenvoimakkuuden säätö (liukusäätimille, arvo 0–1):
`SetMusicVolume`, `SetSFXVolume`, `SetAmbientVolume`, `SetUIVolume`.

---

## 9. Päävalikon äänet

Valikon napeissa oleva **MenuButtonHover**-skripti soittaa äänet nimillä **`UIMove`** (valinta vaihtuu) ja **`UIConfirm`** (valinta vahvistetaan). Lisää nämä äänet prefabin **UI Sound Effects** -listaan. Nimiä voi muuttaa nappien Inspectorissa. Tyhjä kenttä tarkoittaa, ettei ääntä soiteta.

---

## 10. Testaaminen

- **Testaa peli aina päävalikko-scenestä alkaen.** Silloin käytössä on sama AudioManager kuin oikeassa pelissä.
- Jos käynnistät jonkin toisen scenen suoraan Playllä, se toimii vain, jos scenessä on AudioManager-prefab. Prefabin sisältö on silti sama.
- **Window > General > Console** kertoo virheet.

---

## 11. Jos ääni ei soi

Katso ensin Console. Yleisimmät syyt:

| Consolen viesti tai oire | Syy | Korjaus |
|---|---|---|
| `Ääntä '...' ei löytynyt` | Nimi on kirjoitettu eri tavalla tai ääni puuttuu prefabista | Tarkista kirjoitusasu, isot ja pienet kirjaimet. Varmista, että ääni on **prefabin** oikeassa listassa. |
| `Äänellä '...' ei ole AudioClippejä` | Rivin **Clips**-lista on tyhjä | Lisää äänitiedosto |
| `AudioManageria ei löytynyt` | Scenessä ei ole AudioManageria | Lisää AudioManager-prefab sceneen |
| Ääni toimii vain suoraan scenestä testattaessa, ei valikosta | Ääni on lisätty scenen kopioon, ei prefabiin | Lisää ääni prefabiin ja tee scenen kopiolle **Overrides > Revert All** |
| Ääni on liian hiljainen tai ei kuulu | Mixer Group väärä tai Volume 0 | Tarkista rivin Mixer Group ja Volume sekä Audio Mixerin ryhmien volyymit |
| 3D-ääni ei kuulu | Etäisyys liian suuri | Kasvata **Max Distance** tai laske **Spatial Blend** |
| Musiikki ei vaihdu scenen vaihtuessa | Scene Music -listan scenen nimi ei täsmää | Kopioi scenen nimi Project-ikkunasta täsmälleen |
| Törmäysääni ei soi (AudioTrigger) | Puuttuu Collider tai Rigidbody | Lisää objektille molemmat |

---

## 12. Tiimin yhteiset säännöt

- Äänet lisätään **vain prefabiin**. Scenen AudioManager-kopioon ei tehdä muutoksia.
- Jos scenen kopiossa on sinisiä viivoja (omia muutoksia), kirjoita arvot ensin prefabiin ja paina sitten **Overrides > Revert All**.
- Prefab on yksi tiedosto, jota kaikki muokkaavat. **Commitoi muutos heti**, kun olet lisännyt ääniä, ja hae (pull) muiden muutokset ennen kuin aloitat. Muuten GitHubissa syntyy ristiriitoja.
- Älä poista AudioEntry-skriptiä tai AudioManager-prefabia.
- Kirjoitusvirheet äänen nimissä ovat yleisin vika. Kopioi nimi suoraan listasta.
