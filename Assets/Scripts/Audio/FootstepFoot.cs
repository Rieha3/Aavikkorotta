using System;
using UnityEngine;

// =====================================================================
// MUUTOKSET (5.11.2026)
//
// 1. Oletusalusta (Default Surface) on nyt Sand (ennen Stone).
//    HUOM: tämä koskee vain uusia FootstepFoot-komponentteja. Jo olemassa
//    olevissa jaloissa arvo tarkistetaan ja vaihdetaan Inspectorissa.
// 2. Uusi asetus Alerts Guards. Pelaajan jaloissa päällä, vartijoiden ja
//    NPC:iden jaloissa pois. Näin vartijan omat askeleet eivät hälytä
//    vartijoita.
// 3. Lisätty selittävät kommentit ja Tooltipit kaikkiin asetuksiin.
//
// Toiminta lyhyesti:
// - Komponentti laitetaan hahmon kumpaankin jalkaan (yksi per jalka).
// - Joka frame mitataan jalan etäisyys maahan. Kun jalka osuu maahan
//   ja hahmo liikkuu, soitetaan askelääni.
// - Äänen nimi = Sound Prefix + alustan nimi, esim. Footstep_Sand.
// - Toimii pelaajalla, vartijoilla ja NPC:illä. Hahmon pitää olla
//   riggattu niin, että jalat oikeasti nousevat ja laskevat animaatiossa.
//
// Kaikki muutoskohdat on merkitty koodiin kommentilla "MUUTOS".
// =====================================================================

public class FootstepFoot : MonoBehaviour
{
    [Header("Ääni")]
    [Tooltip("Äänen nimen alku. Perään liitetään alustan nimi, esim. Footstep_Sand. " +
             "Vartijoille voi käyttää omaa alkua, esim. Guard_Footstep_, jolloin niille tehdään omat äänet AudioManageriin.")]
    public string soundPrefix = "Footstep_";

    // MUUTOS: oletus Stone -> Sand
    [Tooltip("Alusta, jota käytetään, kun jalan alta ei löydy FootstepSurfacea.")]
    public SurfaceKind defaultSurface = SurfaceKind.Sand;

    // MUUTOS: uusi asetus
    [Tooltip("Päällä: askel voi hälyttää vartijat (pelaajan jalat). " +
             "Pois: askel ei koskaan hälytä vartijoita (vartijoiden ja NPC:iden jalat).")]
    public bool alertsGuards = true;

    [Header("Jalan tunnistus")]
    [Tooltip("Mitä kerroksia (Layer) jalka tunnistaa maaksi. Oletus Everything.")]
    public LayerMask groundMask = ~0;

    [Tooltip("Kuinka lähellä maata jalan pitää olla, jotta se lasketaan maahan osuneeksi (metreinä).")]
    public float touchDistance = 0.3f;

    [Tooltip("Kuinka kauas maasta jalan pitää nousta, ennen kuin seuraava askel voi laueta. Pitää olla suurempi kuin Touch Distance.")]
    public float releaseDistance = 0.4f;

    [Tooltip("Lyhin aika kahden askeleen välillä sekunteina. Kasvata, jos askeleet kuuluvat liian tiheään.")]
    public float minTimeBetweenSteps = 0.15f;

    [Tooltip("Pienin nopeus, jolla askel sallitaan. Estää askeleet, kun hahmo seisoo paikoillaan.")]
    public float minPlayerSpeed = 0.5f;

    [Tooltip("Kuinka kauan liikkeen jälkeen askel vielä sallitaan (sekunteina). Tämä tekee yksittäisistä askelista kuuluvia.")]
    public float moveGraceTime = 0.35f;

    [Header("Hahmo")]
    [Tooltip("Hahmon juuriobjekti. Liikkeen nopeus lasketaan tämän objektin liikkeestä. " +
             "Tyhjä = hierarkian ylin objekti. Toimii myös vartijoilla ja NPC:illä.")]
    public Transform playerRoot;

    [Header("Testaus")]
    [Tooltip("Kirjoittaa Consoleen, milloin askel laukeaa. Laita pois, kun kaikki toimii (erityisesti vartijoilla ja NPC:illä).")]
    public bool showDebug = true;

    // Sisäinen tila
    private bool footDown;                 // onko jalka tällä hetkellä maassa
    private float lastStepTime;            // milloin edellinen askel soi
    private float lastMoveTime = -10f;     // milloin hahmo viimeksi liikkui
    private Vector3 lastRootPos;           // hahmon sijainti edellisellä framella

    private void Start()
    {
        if (playerRoot == null) playerRoot = transform.root;
        lastRootPos = playerRoot.position;

        if (showDebug)
            Debug.Log("FootstepFoot käynnistyi: " + gameObject.name + ", scene: " + gameObject.scene.name);
    }

    private void LateUpdate()
    {
        // Muistetaan, milloin hahmo viimeksi liikkui (vain vaakasuunta lasketaan).
        Vector3 delta = playerRoot.position - lastRootPos;
        delta.y = 0f;
        float rawSpeed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        lastRootPos = playerRoot.position;

        if (rawSpeed > minPlayerSpeed)
            lastMoveTime = Time.time;

        bool recentlyMoving = Time.time - lastMoveTime < moveGraceTime;

        float distance = DistanceToGround();

        // Jalka osui maahan
        if (!footDown && distance <= touchDistance)
        {
            footDown = true;

            if (recentlyMoving && Time.time - lastStepTime > minTimeBetweenSteps)
            {
                Debug.Log("SURFACE LATE OSU");
                lastStepTime = Time.time;
                PlayStep();
            }
        }
        // Jalka nousi riittävän korkealle, seuraava askel sallitaan
        else if (footDown && distance >= releaseDistance)
        {
            footDown = false;
        }
    }

    private void FixedUpdate()
    {
        Debug.Log("SURFACE UPDATE");
    }

    // Mittaa jalan etäisyyden maahan säteellä alaspäin.
    // Palauttaa 999, jos maata ei löydy metrin sisältä.
    private float DistanceToGround()
    {
        Vector3 origin = transform.position + Vector3.up * 0.1f;

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 1f,
            groundMask, QueryTriggerInteraction.Ignore))
        {
            return hit.distance - 0.1f;
        }
        return 999f;
    }

    // Selvittää alustan nimen tässä järjestyksessä:
    // 1. Trigger-alue, jossa on FootstepSurface
    // 2. Jalan alla oleva maa (Collider), jossa tai jonka vanhemmassa on FootstepSurface
    // 3. Default Surface
    private string GetSurfaceName()
    {

        Debug.Log("SURFACE 0");
        Collider[] zones = Physics.OverlapSphere(
            transform.position, 0.1f, ~0, QueryTriggerInteraction.Collide);

        foreach (Collider zone in zones)
        {
            if (!zone.isTrigger) continue;
            FootstepSurface s = zone.GetComponentInParent<FootstepSurface>();
            if (s != null) return s.SurfaceName;
        }
        Debug.Log("SURFACE 1");
        Vector3 origin = transform.position + Vector3.up * 0.1f;

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 1f,
            groundMask, QueryTriggerInteraction.Ignore))
        {
            FootstepSurface s = hit.collider.GetComponentInParent<FootstepSurface>();
            if (s != null) return s.SurfaceName;
        }

        SurfaceKind surface = (SurfaceKind)TerrainSound.terrainSoundIndex;


        Debug.Log("SURFACE LOPPU: " + surface + TerrainSound.terrainSoundIndex);

        defaultSurface = (SurfaceKind)TerrainSound.terrainSoundIndex;

        return defaultSurface.ToString();
    }

    private void PlayStep()
    {
        Debug.Log("SURFACE STEP");
        string surface = GetSurfaceName();

        if (showDebug)
            Debug.Log("ASKEL LAUKESI: " + soundPrefix + surface);

        if (AudioManager.Instance == null)
        {
            Debug.LogWarning("FootstepFoot: AudioManager puuttuu scenestä.");
            return;
        }

        // MUUTOS: alertsGuards välitetään AudioManagerille.
        // Pelaajalla true (askel voi hälyttää vartijat), vartijoilla ja NPC:illä false.
        AudioManager.Instance.PlaySFXAtPosition(soundPrefix + surface, transform.position, alertsGuards);
    }
}