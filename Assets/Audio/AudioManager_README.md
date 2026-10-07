# AudioManager - käyttöohje, rakenne ja esittelymateriaali

## 1. Tarkoitus

AudioManager on Unity-projektin keskitetty äänijärjestelmä. Sen
tarkoitus on tarjota yksi selkeä paikka, jonka kautta pelin musiikki,
ambient-äänet, ääniefektit ja käyttöliittymä-äänet toistetaan ja
reititetään.

Järjestelmä on rakennettu niin, että muu pelikoodi voi pyytää äänen
soittoa nimellä ilman, että jokaisen peliobjektin tarvitsee itse hallita
AudioSource-komponentteja tai AudioMixer-reititystä.

Pääperiaate:

``` text
Pelikoodi / tapahtuma
        |
        v
   AudioManager
        |
        +--> Music
        +--> Ambient
        +--> SFX
        +--> UI
        |
        v
 MainAudioMixer
        |
        v
     Master
```

AudioSystem on tehty prefabiksi ja AudioManager käyttää
singleton-rakennetta sekä `DontDestroyOnLoad`-toimintoa, joten sama
äänijärjestelmä voidaan säilyttää scenejen välillä.

------------------------------------------------------------------------

# 2. Keskeiset tiedostot

## AudioManager.cs

Varsinainen äänijärjestelmä.

Se vastaa muun muassa:

-   musiikin toistamisesta
-   musiikin fade in / fade out -toiminnoista
-   SFX-äänien toistamisesta
-   useiden samanaikaisten SFX-äänien hallinnasta
-   paikallaan olevista 3D-äänistä
-   liikkuvaa Transformia seuraavista 3D-äänistä
-   ambient-äänistä
-   UI-äänistä
-   AudioSource-poolien luomisesta
-   AudioMixer-reitityksestä
-   pääääniryhmien volume-säädöistä
-   AudioSystemin säilyttämisestä scenejen välillä

## AudioEntry.cs

Serializable-tietorakenne, jolla yksittäisen äänen asetukset
määritellään Inspectorissa.

Yksi AudioEntry voi sisältää esimerkiksi:

``` text
Audio Name
Mixer Group
Clips[]
Volume
Pitch
Use Random Pitch
Min Pitch
Max Pitch
Delay
Loop
Spatial Blend
Min Distance
Max Distance
```

Kaikkia asetuksia ei käytetä kaikissa äänityypeissä. Esimerkiksi
UI-äänissä käytetään tarkoituksella vain niille tarpeellisia asetuksia.

------------------------------------------------------------------------

# 3. AudioSystem-prefab

AudioManager sijaitsee `AudioSystem`-GameObjectissa, josta on tehty
prefab.

AudioSystemin ei tarvitse sisältää valmiiksi kaikkia SFX- ja
Ambient-AudioSourceja. AudioManager muodostaa tarvittavat poolit
automaattisesti ajon alussa.

Nykyiset oletuskoot:

``` text
SFX pool:      12 AudioSourcea
Ambient pool:   6 AudioSourcea
```

Jos vapaita sourceja ei ole, järjestelmä pystyy luomaan lisää
AudioSourceja ajon aikana.

Tämä mahdollistaa esimerkiksi useiden samanaikaisten ääniefektien
soittamisen eri paikoista ja eri asetuksilla.

------------------------------------------------------------------------

# 4. Singleton ja scenejen vaihto

AudioManager käyttää singletonia:

``` csharp
public static AudioManager Instance { get; private set; }
```

Ensimmäinen AudioManager asetetaan aktiiviseksi instanssiksi ja
säilytetään:

``` csharp
DontDestroyOnLoad(gameObject);
```

Jos myöhemmin ladattavassa scenessä on toinen AudioSystem, ylimääräinen
instanssi tuhotaan.

Tavoitteena on, että pelissä on aina vain yksi aktiivinen AudioManager.

------------------------------------------------------------------------

# 5. Äänikategoriat

## Music

Musiikille on oma AudioSource ja oma AudioEntry-taulukko.

Tuettuja ominaisuuksia ovat muun muassa:

-   äänen valinta nimellä
-   useita vaihtoehtoisia clippejä
-   volume
-   pitch
-   random pitch
-   loop
-   mixer group
-   delay
-   fade in
-   fade out

Esimerkki:

``` csharp
AudioManager.Instance.PlayMusic("ArabMusic");
```

Fade:

``` csharp
AudioManager.Instance.FadeInMusic("ArabMusic");
AudioManager.Instance.FadeOutMusic();
```

------------------------------------------------------------------------

## Ambient

Ambient-äänet käyttävät omaa pooliaan.

Ambient-järjestelmässä samaa nimettyä ambient-ääntä ei käynnistetä
tarpeettomasti uudelleen, jos se on jo aktiivinen tai odottaa delayta.

Esimerkki:

``` csharp
AudioManager.Instance.PlayAmbient("Camel");
```

Pysäytys:

``` csharp
AudioManager.Instance.StopAmbient("Camel");
```

Kaikkien ambient-äänien pysäytys:

``` csharp
AudioManager.Instance.StopAllAmbient();
```

------------------------------------------------------------------------

## SFX

SFX-äänet käyttävät AudioSource-poolia. Tämä mahdollistaa useita
samanaikaisia ääniefektejä.

Tavallinen SFX:

``` csharp
AudioManager.Instance.PlaySFX("BirdFlock");
```

Kaikki SFX-äänet voidaan pysäyttää:

``` csharp
AudioManager.Instance.StopAllSFX();
```

### Kiinteään maailmanpisteeseen sijoitettu SFX

``` csharp
AudioManager.Instance.PlaySFXAtPosition(
    "BirdFlock",
    transform.position
);
```

AudioSource sijoitetaan annettuun maailmanpisteeseen. Ääni jää siihen
pisteeseen, vaikka alkuperäinen peliobjekti liikkuisi pois.

### Liikkuvaa objektia seuraava SFX

``` csharp
AudioManager.Instance.PlaySFXAttached(
    "BirdFlockLento",
    transform
);
```

AudioManager päivittää pooled AudioSourcen sijaintia niin kauan kuin
ääni on aktiivinen.

Tätä voidaan käyttää esimerkiksi:

-   eläimiin
-   ajoneuvoihin
-   liikkuviin koneisiin
-   ammuksiin
-   muihin liikkuviin 3D-äänilähteisiin

Varsinainen peliobjektin liikkuminen ei kuulu AudioManagerille.
AudioManager ainoastaan seuraa sille annettua Transformia.

------------------------------------------------------------------------

## UI

UI-äänet on tarkoitettu lyhyisiin valikon ääniin:

-   klikkaus
-   valinta
-   vahvistus
-   vastaavat lyhyet käyttöliittymäpalautteet

Esimerkki:

``` csharp
AudioManager.Instance.PlayUI("TestUI");
```

UI-äänet eivät tarvitse:

-   delayta
-   looppia
-   3D-spatialisaatiota
-   min/max distance -asetuksia

UI-äänien ei myöskään tarvitse mennä päällekkäin. Uusi UI-ääni voi
korvata edellisen.

------------------------------------------------------------------------

# 6. AudioSource-poolaus

SFX- ja Ambient-äänille ei luoda jokaista soittoa varten uutta
GameObjectia.

Sen sijaan AudioManager ylläpitää pooleja:

``` text
sfxPool
ambientPool
```

Play Modessa AudioSystemin alle syntyy esimerkiksi:

``` text
AudioSystem
├─ SFX_Pooled_0
├─ SFX_Pooled_1
├─ ...
├─ Ambient_Pooled_0
├─ Ambient_Pooled_1
└─ ...
```

Kun ääni loppuu, AudioSource vapautuu uudelleen käytettäväksi.

Poolaus mahdollistaa:

-   samanaikaiset äänet
-   eri maailmanpaikat
-   eri pitch-arvot
-   eri mixer-reititykset
-   AudioSourcejen uudelleenkäytön

AudioSource voidaan myös varata delayn tai liikkuvan äänen ajaksi, jotta
toinen ääni ei ota samaa sourcea kesken käytön.

------------------------------------------------------------------------

# 7. 2D- ja 3D-äänet

`Spatial Blend` määrittää äänen 2D/3D-käyttäytymistä.

``` text
0 = täysin 2D
1 = täysin 3D
```

3D-äänissä käytetään lisäksi:

``` text
Min Distance
Max Distance
```

Surround-paikannus perustuu Unityn 3D-audioon: äänen maailmanpaikka
suhteessa AudioListeneriin määrää sen kuuluvan suunnan.

AudioManager ei siis kovakoodaa esimerkiksi "vasen kaiutin" tai "oikea
takakaiutin" -kanavia.

------------------------------------------------------------------------

# 8. Random pitch ja useat clipit

AudioEntry voi sisältää useita AudioClippejä.

AudioManager valitsee niistä satunnaisesti yhden:

``` text
Clips
├─ Element 0
├─ Element 1
└─ Element 2
```

Tätä voidaan käyttää vaihtelun luomiseen esimerkiksi askelissa,
eläinäänissä tai törmäyksissä.

Random Pitch voidaan ottaa erikseen käyttöön:

``` text
Use Random Pitch = true
Min Pitch
Max Pitch
```

Tällöin saman clipin toistot eivät kuulosta täysin identtisiltä.

Clip-taulukossa sallitaan tarkoituksella myös tyhjä elementti, jos
satunnainen hiljainen toisto halutaan osaksi sisältöä.

------------------------------------------------------------------------

# 9. AudioMixer

Projektissa käytetään `MainAudioMixer`-mixeriä.

Rakenne:

``` text
Master
├─ Music
├─ Ambient
│  ├─ Ambient_Nature
│  └─ Ambient_Crowd
├─ SFX
│  ├─ Player
│  │  ├─ Player_Movement
│  │  └─ Player_Actions
│  ├─ NPC
│  ├─ Environment
│  │  ├─ Env_Interactive
│  │  └─ Env_Wildlife
│  └─ Bazaar
└─ UI
```

Esimerkiksi BirdFlock voidaan reitittää:

``` text
Master
 -> SFX
    -> Environment
       -> Env_Wildlife
```

Camel voidaan reitittää:

``` text
Master
 -> Ambient
    -> Ambient_Nature
```

Hierarkian ansiosta ääntä voidaan myöhemmin säätää joko ylemmältä
tasolta tai tarkemmasta alaryhmästä.

------------------------------------------------------------------------

# 10. Pelaajan volume-säädöt

AudioMixerista on exposattu neljä pääparametria:

``` text
musicVolume
ambientVolume
sfxVolume
uiVolume
```

AudioManagerissa niitä ohjataan:

``` csharp
SetMusicVolume(float volume)
SetAmbientVolume(float volume)
SetSFXVolume(float volume)
SetUIVolume(float volume)
```

Metodit odottavat lineaarista arvoa välillä 0-1 ja muuttavat sen
AudioMixerille sopivaksi desibeliarvoksi.

Perusmuunnos:

``` csharp
float decibels =
    Mathf.Log10(Mathf.Max(volume, 0.0001f)) * 20f;
```

Esimerkiksi:

``` text
1.0 -> 0 dB
0.2 -> noin -14 dB
```

Näin Unityn Settings-valikon sliderit voidaan myöhemmin kytkeä
AudioManageriin.

------------------------------------------------------------------------

# 11. AudioEntryn validointi

AudioManagerin `OnValidate()` tarkistaa Inspectorissa muun muassa:

``` text
Min Pitch <= Max Pitch
Min Distance <= Max Distance
```

Tavoitteena on estää selvästi ristiriitaiset Inspector-asetukset jo
editorissa.

------------------------------------------------------------------------

# 12. Äänen lisääminen - tiivis käyttöohje

Kun peliin lisätään uusi ääni:

1.  Valitse AudioSystem.
2.  Valitse oikea AudioManagerin lista:
    -   Music
    -   Sound Effects
    -   Ambient
    -   UI Sound Effects
3.  Lisää uusi AudioEntry.
4.  Anna sille yksilöllinen `Audio Name`.
5.  Lisää yksi tai useampi AudioClip.
6.  Valitse oikea Mixer Group.
7.  Aseta volume ja tarvittaessa pitch.
8.  SFX/Ambient-äänissä määritä tarvittaessa 3D-asetukset.
9.  Kutsu ääntä pelikoodista AudioManagerin kautta.

Esimerkiksi:

``` csharp
AudioManager.Instance.PlaySFX("DoorOpen");
```

Tavoitteena on, ettei muu pelikoodi tarvitse tietoa siitä, missä
AudioSource sijaitsee tai mihin AudioMixerGroupiin ääni kuuluu.

------------------------------------------------------------------------

# 13. UML-kaavio

Alla oleva Mermaid-kaavio voidaan näyttää esimerkiksi GitHubin
README-tiedostossa Mermaid-tuetussa ympäristössä.

``` mermaid
classDiagram

class AudioManager {
    +Instance : AudioManager
    +mainAudioMixer : AudioMixer
    +musicSource : AudioSource
    +uiSource : AudioSource
    +music : AudioEntry[]
    +soundEffects : AudioEntry[]
    +ambient : AudioEntry[]
    +uiSoundEffects : AudioEntry[]

    -sfxPool : List~AudioSource~
    -ambientPool : List~AudioSource~
    -reservedSfxSources : HashSet~AudioSource~
    -reservedAmbientSources : HashSet~AudioSource~
    -activeAmbientSources : Dictionary

    +PlayMusic(audioName)
    +StopMusic()
    +FadeInMusic(audioName)
    +FadeOutMusic()

    +PlaySFX(audioName)
    +PlaySFXAtPosition(audioName, position)
    +PlaySFXAttached(audioName, target)
    +StopAllSFX()

    +PlayAmbient(audioName)
    +StopAmbient(audioName)
    +StopAllAmbient()

    +PlayUI(audioName)

    +SetMusicVolume(volume)
    +SetAmbientVolume(volume)
    +SetSFXVolume(volume)
    +SetUIVolume(volume)

    -CreatePooledSource()
    -GetAvailableSource()
    -FindEntry()
    -HasClips()
}

class AudioEntry {
    +audioName : string
    +mixerGroup : AudioMixerGroup
    +clips : AudioClip[]
    +volume : float
    +pitch : float
    +useRandomPitch : bool
    +minPitch : float
    +maxPitch : float
    +delay : float
    +loop : bool
    +spatialBlend : float
    +minDistance : float
    +maxDistance : float
}

class AudioMixer {
    +musicVolume
    +ambientVolume
    +sfxVolume
    +uiVolume
}

class AudioSource {
    +clip
    +volume
    +pitch
    +loop
    +spatialBlend
    +outputAudioMixerGroup
}

AudioManager "1" *-- "*" AudioEntry : contains
AudioManager "1" --> "1" AudioMixer : controls
AudioManager "1" o-- "*" AudioSource : pools/uses
AudioEntry "*" --> "1" AudioMixer : routes through group
```

## Yksinkertaistettu toimintakaavio

``` text
                   +------------------+
                   |   Game systems   |
                   | Events / Objects |
                   +--------+---------+
                            |
                            | Play by Audio Name
                            v
                   +------------------+
                   |   AudioManager   |
                   +---+---+---+---+--+
                       |   |   |   |
             +---------+   |   |   +---------+
             v             v   v             v
          Music        Ambient SFX           UI
        AudioSource      Pool  Pool       AudioSource
             \             |   |             /
              \            |   |            /
               +-----------+---+-----------+
                           |
                           v
                    MainAudioMixer
                           |
                           v
                         Master
                           |
                           v
                      AudioListener
```

------------------------------------------------------------------------

# 14. Rakentamisen prosessi

AudioManageria ei rakennettu yhtenä suurena kertaratkaisuna, vaan
ominaisuuksia lisättiin ja testattiin vaiheittain.

Prosessi eteni pääpiirteissään näin:

### 1. Perusrakenne

Aluksi rakennettiin AudioManager ja AudioEntry sekä yksinkertainen
musiikin ja ääniefektien toisto.

### 2. New Input System -testaus

Testinäppäimillä varmistettiin yksittäisten toimintojen toiminta.
Projektissa käytetään Unityn New Input Systemiä, joten testikoodi
muutettiin käyttämään `Keyboard.current`-rajapintaa.

Testinäppäimet poistettiin tuotantoversiosta ennen prefab-vaihetta.

### 3. Singleton ja DontDestroyOnLoad

AudioSystem muutettiin pysyväksi järjestelmäksi, joka säilyy scenejen
välillä.

Samalla varmistettiin, ettei uusi scene luo toista aktiivista
AudioManageria.

### 4. Poolaus

SFX- ja Ambient-äänille rakennettiin AudioSource-poolit.

Tällä ratkaistiin samanaikaisten äänien tarve ilman, että jokaiselle
äänelle tarvitaan valmiiksi oma AudioSource.

### 5. Delay ja sourcejen varaaminen

Delay-äänien kohdalla huomattiin, että AudioSource täytyy varata jo
ennen varsinaisen äänen käynnistymistä.

Tätä varten lisättiin reserved-source-rakenteet.

### 6. Ambient-hallinta

Ambient-äänille lisättiin aktiivisten äänien seuranta, jotta sama
looppaava ambient ei käynnisty vahingossa useita kertoja.

### 7. 3D-äänet

SFX-järjestelmään lisättiin kaksi erilaista 3D-tapaa:

``` text
PlaySFXAtPosition
PlaySFXAttached
```

Ensimmäinen jää maailmanpisteeseen. Toinen seuraa liikkuvaa Transformia.

Liikkuvaa ääntä testattiin erillisellä liikkuvalla testipisteellä.

### 8. Fade-toiminnot

Musiikille lisättiin fade in ja fade out sekä suojaus nolla- tai
negatiivista fade-aikaa vastaan.

### 9. UI-äänet

UI-äänet pidettiin tarkoituksella yksinkertaisina, koska niitä käytetään
vain lyhyisiin valikkoääniin.

### 10. AudioMixer

Äänet jaettiin Music-, Ambient-, SFX- ja UI-ryhmiin sekä tarkempiin
alaryhmiin.

Pääryhmien volume-parametrit exposattiin koodille.

### 11. Volume-metodit

Rakennettiin neljä 0-1 slideriarvoja vastaanottavaa volume-metodia ja
testattiin jokainen ryhmä erikseen.

### 12. Testikoodin siivous

Kun ominaisuudet oli todettu toimiviksi, väliaikaiset näppäintestit ja
sceneen sidottu testipiste poistettiin AudioManagerista.

### 13. Prefab

AudioSystem muutettiin prefabiksi.

Poolien todettiin syntyvän oikein ajon aikana, joten niitä ei tarvitse
tallentaa prefabissa valmiina child-objekteina.

------------------------------------------------------------------------

# 15. Esittelypäivä - ehdotus puheenvuoroksi

## Lyhyt noin 2 minuutin versio

> Me rakensimme projektille keskitetyn AudioManagerin. Ajatuksena oli,
> ettei jokaisen peliobjektin tarvitse hallita ääniä erikseen, vaan muu
> peli voi pyytää AudioManagerilta äänen nimellä.
>
> Järjestelmä jakaa äänet neljään pääluokkaan: musiikkiin,
> ambient-ääniin, SFX-ääniin ja UI-ääniin. Näiden alla AudioMixerissa on
> vielä tarkempia ryhmiä, esimerkiksi player-, environment- ja
> wildlife-äänille.
>
> SFX- ja ambient-äänissä käytämme AudioSource-poolausta. Sen ansiosta
> useita ääniä voidaan soittaa yhtä aikaa eri paikoista ilman, että
> jokaiselle äänelle rakennetaan oma pysyvä AudioSource.
>
> 3D-äänissä teimme kaksi toimintatapaa. Ääni voidaan jättää tiettyyn
> maailmanpisteeseen tai se voidaan kiinnittää liikkuvaan Transformiin,
> jolloin ääni seuraa esimerkiksi eläintä tai ajoneuvoa.
>
> AudioManager on singleton ja DontDestroyOnLoad, joten se voidaan pitää
> hengissä scenejen välillä. Teimme siitä myös prefabin.
>
> Lisäksi AudioMixerin Music-, Ambient-, SFX- ja UI-volumet ovat
> koodista säädettäviä. Ne voidaan kytkeä suoraan pelin Settings-valikon
> slidereihin.
>
> Rakensimme järjestelmän pienissä vaiheissa ja testasimme ominaisuudet
> erikseen ennen testikoodin poistamista ja prefabiksi tekemistä.

------------------------------------------------------------------------

# 16. Esittelypäivä - pidempi rakenne

Jos aikaa on noin 5-8 minuuttia, esitys voidaan jakaa näin:

## A. Ongelma

"Pelissä on paljon erityyppisiä ääniä. Jos jokainen objekti hoitaa omat
AudioSourcensa ja asetuksensa itse, kokonaisuudesta tulee nopeasti
vaikeasti hallittava."

## B. Ratkaisu

"Rakensimme yhden keskitetyn AudioManagerin, jonka kautta pelin äänet
voidaan käynnistää tunnisteella."

Näytä esimerkiksi:

``` csharp
AudioManager.Instance.PlaySFX("BirdFlock");
```

Tässä on hyvä korostaa, että kutsuvan objektin ei tarvitse tietää:

-   mitä AudioClipiä käytetään
-   mikä volume on
-   mikä pitch on
-   mihin Mixer Groupiin ääni kuuluu
-   mitä pooled AudioSourcea käytetään

## C. AudioEntry

Näytä Inspectorista yksi AudioEntry.

Selitä, että äänen sisältö ja tekniset asetukset ovat Inspectorissa
eivätkä hajallaan pelikoodissa.

## D. Poolaus

Näytä Play Modessa AudioSystemin alle syntyvät:

``` text
SFX_Pooled_...
Ambient_Pooled_...
```

Selitä:

"Kun ääni loppuu, sama AudioSource voidaan käyttää uudelleen."

## E. 3D-audio

Demonstroi ero:

``` text
PlaySFXAtPosition
vs.
PlaySFXAttached
```

Ensimmäinen ääni jää paikalleen.

Toinen seuraa liikkuvaa objektia.

## F. Mixer

Näytä MainAudioMixerin hierarkia.

Korosta erityisesti sitä, että hierarkkinen rakenne mahdollistaa sekä
yleiset että tarkemmat säädöt.

Esimerkiksi:

``` text
SFX
 -> Environment
    -> Env_Wildlife
```

## G. Settings-yhteys

Näytä neljä exposed-parametria:

``` text
musicVolume
ambientVolume
sfxVolume
uiVolume
```

Selitä, että AudioManager muuttaa tavallisen 0-1 slideriarvon
desibeleiksi.

## H. Kehitysprosessi

Tässä kannattaa kertoa myös ongelmanratkaisusta, ei vain
lopputuloksesta.

Hyviä esimerkkejä:

-   New Input System vs. vanha Input API
-   singleton ja scenejen vaihto
-   delayn aikana AudioSourcen varaaminen
-   poolin kasvattaminen, jos vapaita sourceja ei ole
-   liikkuvan 3D-äänen seuraaminen
-   testinäppäinten käyttäminen yhden ominaisuuden testaamiseen
    kerrallaan
-   testikoodin poistaminen ennen prefabia

Tämä osoittaa paremmin ohjelmistokehitysprosessia kuin pelkkä valmiin
järjestelmän näyttäminen.

------------------------------------------------------------------------

# 17. Esittelyssä demonstroitavat asiat

Hyvä lyhyt live-demo olisi:

``` text
1. Näytä AudioSystem-prefab.
2. Näytä yksi AudioEntry Inspectorissa.
3. Käynnistä Play Mode.
4. Näytä automaattisesti syntyvä AudioSource-pooli.
5. Soita yksi tavallinen SFX.
6. Soita liikkuva 3D-SFX.
7. Näytä AudioMixer.
8. Muuta yhden pääryhmän volumea.
9. Vaihda sceneä ja näytä AudioSystemin säilyminen.
```

Demon kannattaa pitää lyhyenä. Sen tehtävä on näyttää arkkitehtuuri
käytännössä, ei käydä jokaista metodia läpi.

------------------------------------------------------------------------

# 18. Mitä kannattaa sanoa suunnitteluratkaisuista

### Miksi yksi AudioManager?

Koska se keskittää äänten toiston, asetukset ja mixer-reitityksen yhteen
paikkaan.

### Miksi AudioEntry?

Koska pelin äänisisältöä voidaan määrittää Inspectorissa ilman, että
jokaista ääntä varten kirjoitetaan omaa koodia.

### Miksi poolaus?

Koska samaan aikaan voi soida useita SFX- ja ambient-ääniä, ja
AudioSourceja voidaan käyttää uudelleen.

### Miksi AudioMixer?

Koska sillä voidaan hallita kokonaisia ääniryhmiä sekä rakentaa
myöhemmin pelaajan ääniasetukset.

### Miksi singleton?

Koska pelissä halutaan yksi keskitetty AudioManager, joka voidaan
säilyttää scenejen välillä.

### Miksi prefab?

Koska valmis AudioSystem voidaan ottaa käyttöön eri sceneissä/projektin
rakenteessa yhdenmukaisesti.

------------------------------------------------------------------------

# 19. Nykyisen version rajaus

Tämä README kuvaa AudioManagerin tämänhetkistä rakennetta.

Järjestelmää voidaan edelleen laajentaa esimerkiksi:

-   master volume
-   mute
-   mixer snapshotit
-   pause-menu-audio
-   tarkemmat category-volume-asetukset
-   scene- tai aluekohtainen ambient-logiikka
-   crossfade kahden musiikkikappaleen välillä
-   äänten prioriteetit
-   poolien maksimikoot
-   yksittäisen liikkuvan SFX-instanssin pysäyttäminen
-   tallennetut käyttäjän volume-asetukset

Nämä eivät ole välttämättömiä nykyisen perusrakenteen toiminnalle.

------------------------------------------------------------------------

# 20. Tiivistelmä

AudioManagerin nykyinen arkkitehtuuri tarjoaa:

``` text
[✓] Singleton
[✓] DontDestroyOnLoad
[✓] AudioSystem-prefab
[✓] Music
[✓] Ambient
[✓] SFX
[✓] UI
[✓] AudioEntry-data
[✓] Useita clippejä per entry
[✓] Volume ja pitch
[✓] Random pitch
[✓] Delay
[✓] Loop
[✓] 2D / 3D audio
[✓] Min / Max Distance
[✓] Kiinteä 3D-SFX
[✓] Liikkuvaa Transformia seuraava SFX
[✓] SFX-pool
[✓] Ambient-pool
[✓] Poolin dynaaminen kasvaminen
[✓] Ambient-äänten aktiivisuuden seuranta
[✓] Music fade in / fade out
[✓] AudioMixer-reititys
[✓] Music volume
[✓] Ambient volume
[✓] SFX volume
[✓] UI volume
[✓] Inspector-validointi
```

Perusidea voidaan tiivistää yhteen lauseeseen:

**Muu peli kertoo AudioManagerille, mikä ääni halutaan soittaa;
AudioManager huolehtii siitä, miten ja mistä se soitetaan.**
