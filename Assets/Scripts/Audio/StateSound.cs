using UnityEngine;
using UnityEngine.Audio;
using System.Collections.Generic;

public enum StateSoundMode
{
    OneShot,          // soi kerran, esim. Jump, Landing, Vault-aloitus
    LoopWhileInState  // soi niin kauan kuin tilassa ollaan, esim. Fly, Zipline
}

public class StateSound : StateMachineBehaviour
{
    [Header("Tila")]
    public StateSoundMode mode = StateSoundMode.OneShot;

    [Header("OneShot – käyttää olemassa olevaa AudioManageria")]
    [Tooltip("Täytyy vastata AudioManagerin SFX-listan audioNamea.")]
    public string audioName;

    [Header("Loop – määritellään suoraan tässä, AudioManageria ei tarvita")]
    public AudioClip[] loopClips;
    public AudioMixerGroup loopMixerGroup;
    [Range(0f, 1f)] public float loopVolume = 1f;
    [Range(0.1f, 3f)] public float loopPitch = 1f;
    [Range(0f, 1f)] public float loopSpatialBlend = 1f;
    public float loopMinDistance = 1f;
    public float loopMaxDistance = 50f;
    [Header("3D Sound Settings")]
    public AudioRolloffMode rolloffMode = AudioRolloffMode.Logarithmic;

    public float dopplerLevel = 1f;
    public float spread = 0f;

    public AnimationCurve customRolloffCurve =
        AnimationCurve.Linear(0f, 1f, 1f, 0f);

    // Muistaa jokaisen Animatorin oman loop-AudioSourcen,
    // jotta esim. monta lintua ei sekoitu keskenään.
    private static readonly Dictionary<EntityId, AudioSource> activeLoops =
    new Dictionary<EntityId, AudioSource>();

    public override void OnStateEnter(Animator animator, AnimatorStateInfo info, int layer)
    {
        if (mode == StateSoundMode.OneShot)
        {
            AudioManager.Instance.PlaySFXAttached(audioName, animator.transform);
        }
        else
        {
            StartLoop(animator);
        }
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo info, int layer)
    {
        if (mode == StateSoundMode.LoopWhileInState)
        {
            StopLoop(animator);
        }
    }

    private void StartLoop(Animator animator)
    {
        EntityId id = animator.GetEntityId(); 
        if (activeLoops.ContainsKey(id)) return; // jo soimassa, ei aloiteta uudestaan

        if (loopClips == null || loopClips.Length == 0) return;

        AudioSource source = animator.GetComponent<AudioSource>();
        if (source == null)
        {
            source = animator.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
        }

        source.clip = loopClips[Random.Range(0, loopClips.Length)];
        source.volume = loopVolume;
        source.pitch = loopPitch;
        source.loop = true;

        source.spatialBlend = loopSpatialBlend;
        source.minDistance = loopMinDistance;
        source.maxDistance = loopMaxDistance;

        source.rolloffMode = rolloffMode;
        source.dopplerLevel = dopplerLevel;
        source.spread = spread;

        if (rolloffMode == AudioRolloffMode.Custom)
        {
            source.SetCustomCurve(
                AudioSourceCurveType.CustomRolloff,
                customRolloffCurve);
        }

        source.outputAudioMixerGroup = loopMixerGroup;
        source.Play();

        Debug.Log(
    $"Bird Audio Settings | " +
    $"Volume={source.volume} | " +
    $"Spatial={source.spatialBlend} | " +
    $"Min={source.minDistance} | " +
    $"Max={source.maxDistance}"
);

        activeLoops[id] = source;
    }

    private void StopLoop(Animator animator)
    {
        EntityId id = animator.GetEntityId();
        if (activeLoops.TryGetValue(id, out AudioSource source))
        {
            if (source != null) source.Stop();
            activeLoops.Remove(id);
        }
    }
}