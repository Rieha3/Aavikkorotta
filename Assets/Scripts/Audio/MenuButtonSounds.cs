using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Soittaa valikon UI-äänet AudioManagerin kautta.
///
/// Liitä YKSI kappale napit sisältävään paneeliin (esim. ButtonContainer).
/// Script hoitaa kaikki sen alla olevat napit:
/// - Select-ääni: aina kun valinta siirtyy napille (hiiri, nuolet/WASD tai gamepad)
/// - Click-ääni: kun nappia painetaan
///
/// Toimii sekä main menussa että pause menussa. Tyhjä ääninimi = ei ääntä.
/// Äänen pitää olla AudioManagerin UI Sounds -listassa (Audio Name).
/// </summary>
public class MenuButtonSounds : MonoBehaviour
{
    [Header("Äänten nimet (AudioManagerin UI Sounds -lista)")]
    [Tooltip("Soi kun valinta siirtyy napille. Tyhjä = ei ääntä.")]
    [SerializeField] private string selectSoundName = "";

    [Tooltip("Soi kun nappia painetaan. Tyhjä = ei ääntä.")]
    [SerializeField] private string clickSoundName = "";

    [Header("Asetukset")]
    [Tooltip("Valikon avautuessa ensimmäinen automaattinen valinta ei soita ääntä " +
             "tämän ajan (sekuntia) sisällä.")]
    [SerializeField] private float ignoreSelectionAfterEnable = 0.15f;

    private readonly List<Button> buttons = new List<Button>();
    private GameObject lastSelected;
    private float ignoreUntil;

    private void OnEnable()
    {
        // Rekisteröidään klikkaus kaikille paneelin napeille (myös piilotetuille).
        // Jos nappeja lisätään ajon aikana, paneeli pitää kytkeä pois ja takaisin päälle.
        buttons.Clear();
        GetComponentsInChildren<Button>(true, buttons);

        foreach (Button b in buttons)
        {
            b.onClick.AddListener(PlayClick);
        }

        // Valikon avautuessa tehtävä automaattinen valinta ei saa soida
        ignoreUntil = Time.unscaledTime + ignoreSelectionAfterEnable;

        lastSelected = EventSystem.current != null
            ? EventSystem.current.currentSelectedGameObject
            : null;
    }

    private void OnDisable()
    {
        foreach (Button b in buttons)
        {
            if (b != null) b.onClick.RemoveListener(PlayClick);
        }

        buttons.Clear();
    }

    private void Update()
    {
        EventSystem es = EventSystem.current;
        if (es == null) return;

        GameObject current = es.currentSelectedGameObject;

        // Valinnan hetkellinen katoaminen ei ole uusi valinta
        // (esim. MenuSelectionKeeper palauttaa saman napin heti takaisin).
        if (current == null || current == lastSelected) return;

        lastSelected = current;

        if (Time.unscaledTime < ignoreUntil) return;

        // Soitetaan ääni vain tämän paneelin omille elementeille
        if (!current.transform.IsChildOf(transform)) return;

        Play(selectSoundName);
    }

    private void PlayClick()
    {
        Play(clickSoundName);
    }

    private void Play(string soundName)
    {
        if (string.IsNullOrEmpty(soundName)) return;
        if (AudioManager.Instance == null) return;

        AudioManager.Instance.PlayUI(soundName);
    }
}