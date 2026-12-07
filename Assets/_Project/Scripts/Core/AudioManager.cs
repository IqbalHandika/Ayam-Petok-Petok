using UnityEngine;

namespace CluckOfTheColosseum
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource ambienceSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource crowdSfxSource;

        [Header("BGM & Ambience Clips")]
        [SerializeField] private AudioClip bgmMainMenu;
        [SerializeField] private AudioClip bgmArenaLoop;
        [SerializeField] private AudioClip ambienceColosseumLoop;

        [Header("Combat Move SFX")]
        [SerializeField] private AudioClip sfxPeckSwing;
        [SerializeField] private AudioClip sfxJumpKickSwing;
        [SerializeField] private AudioClip sfxAirKick;
        [SerializeField] private AudioClip sfxHit;
        [SerializeField] private AudioClip sfxHitHeavy;
        [SerializeField] private AudioClip sfxBlock;
        [SerializeField] private AudioClip sfxGuardBreak;
        [SerializeField] private AudioClip sfxDash;
        [SerializeField] private AudioClip sfxJump;
        [SerializeField] private AudioClip sfxWingFlutter;
        [SerializeField] private AudioClip sfxFootstepSand;
        [SerializeField] private AudioClip sfxBossShockwave;
        [SerializeField] private AudioClip sfxEggAimLock;
        [SerializeField] private AudioClip sfxEggFire;
        [SerializeField] private AudioClip sfxEggSplat;

        [Header("Match & UI SFX")]
        [SerializeField] private AudioClip sfxCountdownBeep;
        [SerializeField] private AudioClip sfxFightHorn;
        [SerializeField] private AudioClip sfxLevelUp;
        [SerializeField] private AudioClip sfxPlayerKO;
        [SerializeField] private AudioClip sfxBossPhase2;
        [SerializeField] private AudioClip sfxVictory;
        [SerializeField] private AudioClip sfxButtonClick;

        [Header("Crowd SFX")]
        [SerializeField] private AudioClip sfxCrowdCheer;
        [SerializeField] private AudioClip sfxCrowdGasp;
        [SerializeField] private AudioClip[] sfxChickenClucks;

        [Header("Volume Settings")]
        [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.42f;
        [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.56f;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.88f;
        [SerializeField, Range(0f, 1f)] private float crowdVolume = 0.78f;
        [SerializeField] private bool persistAcrossScenes = true;

        private float lastFootstepTime = -10f;
        private float lastFlutterTime = -10f;
        private float lastCluckTime = -10f;
        private float lastCrowdCheerTime = -10f;
        private float lastCrowdGaspTime = -10f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // Preserve existing persistent AudioManager while copying any missing clips from scene instance
                Instance.AdoptMissingClipsFrom(this);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (persistAcrossScenes)
            {
                DontDestroyOnLoad(gameObject);
            }

            EnsureAudioSources();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void PlayMainMenuBGM()
        {
            PlayBGM(bgmMainMenu);
            PlayArenaAmbience(0.68f);
        }

        public void PlayArenaBGM()
        {
            PlayBGM(bgmArenaLoop != null ? bgmArenaLoop : bgmMainMenu);
            PlayArenaAmbience(1.0f);
        }

        public void PlayBGM(AudioClip clip)
        {
            EnsureAudioSources();
            if (bgmSource == null || clip == null)
            {
                return;
            }

            if (bgmSource.clip == clip && bgmSource.isPlaying)
            {
                bgmSource.volume = bgmVolume;
                return;
            }

            bgmSource.clip = clip;
            bgmSource.volume = bgmVolume;
            bgmSource.loop = true;
            bgmSource.Play();
        }

        public void StopBGM()
        {
            if (bgmSource != null && bgmSource.isPlaying)
            {
                bgmSource.Stop();
            }
        }

        public void PlayArenaAmbience(float volumeScale = 1f)
        {
            EnsureAudioSources();
            if (ambienceSource == null || ambienceColosseumLoop == null)
            {
                return;
            }

            ambienceSource.volume = Mathf.Clamp01(ambienceVolume * volumeScale);
            if (ambienceSource.clip == ambienceColosseumLoop && ambienceSource.isPlaying)
            {
                return;
            }

            ambienceSource.clip = ambienceColosseumLoop;
            ambienceSource.loop = true;
            ambienceSource.Play();
        }

        public void StopAmbience()
        {
            if (ambienceSource != null && ambienceSource.isPlaying)
            {
                ambienceSource.Stop();
            }
        }

        // Combat Moves & Impacts
        public void PlayPeckSwing(float volumeScale = 0.72f) => PlaySFX(sfxPeckSwing, volumeScale, 0.12f);
        public void PlayJumpKickSwing(float volumeScale = 0.90f) => PlaySFX(sfxJumpKickSwing, volumeScale, 0.08f);
        public void PlayAirKick(float volumeScale = 0.80f) => PlaySFX(sfxAirKick != null ? sfxAirKick : sfxPeckSwing, volumeScale, 0.12f);
        public void PlayHit(float volumeScale = 0.95f) => PlaySFX(sfxHit, volumeScale, 0.10f);
        public void PlayHitHeavy(float volumeScale = 1.0f) => PlaySFX(sfxHitHeavy != null ? sfxHitHeavy : sfxHit, volumeScale, 0.07f);
        public void PlayBlock(float volumeScale = 0.92f) => PlaySFX(sfxBlock, volumeScale, 0.08f);
        public void PlayGuardBreak(float volumeScale = 1.0f) => PlaySFX(sfxGuardBreak != null ? sfxGuardBreak : sfxBlock, volumeScale, 0.04f);
        public void PlayDash(float volumeScale = 0.88f) => PlaySFX(sfxDash, volumeScale, 0.08f);
        public void PlayJump(float volumeScale = 0.82f) => PlaySFX(sfxJump != null ? sfxJump : sfxDash, volumeScale, 0.10f);
        public void PlayBossShockwave(float volumeScale = 1.0f) => PlaySFX(sfxBossShockwave != null ? sfxBossShockwave : sfxHitHeavy, volumeScale, 0.05f);
        public void PlayEggAimLock(float volumeScale = 0.65f) => PlaySFX(sfxEggAimLock, volumeScale, 0.04f);
        public void PlayEggFire(float volumeScale = 0.92f) => PlaySFX(sfxEggFire, volumeScale, 0.08f);
        public void PlayEggSplat(float volumeScale = 0.88f) => PlaySFX(sfxEggSplat, volumeScale, 0.10f);

        public void PlayWingFlutter(float volumeScale = 0.52f)
        {
            if (Time.unscaledTime - lastFlutterTime < 0.17f)
            {
                return;
            }
            lastFlutterTime = Time.unscaledTime;
            PlaySFX(sfxWingFlutter, volumeScale, 0.12f);
        }

        public void PlayFootstepSand(float volumeScale = 0.34f)
        {
            if (Time.unscaledTime - lastFootstepTime < 0.11f)
            {
                return;
            }
            lastFootstepTime = Time.unscaledTime;
            PlaySFX(sfxFootstepSand, volumeScale, 0.18f);
        }

        // Match & UI Events
        public void PlayCountdownBeep(float volumeScale = 0.82f) => PlaySFX(sfxCountdownBeep, volumeScale, 0.03f);
        public void PlayFightHorn(float volumeScale = 0.95f) => PlaySFX(sfxFightHorn, volumeScale, 0.02f);
        public void PlayLevelUp() => PlaySFX(sfxLevelUp, 0.95f, 0f);
        public void PlayPlayerKO() => PlaySFX(sfxPlayerKO, 0.95f, 0f);
        public void PlayBossPhase2() => PlaySFX(sfxBossPhase2, 1.0f, 0f);
        public void PlayVictory() => PlaySFX(sfxVictory != null ? sfxVictory : sfxLevelUp, 0.95f, 0f);
        public void PlayButtonClick() => PlaySFX(sfxButtonClick, 0.82f, 0.04f);

        // Crowd Reactions & Gibberish Clucks
        public void PlayCrowdCheer(float volumeScale = 0.85f)
        {
            if (sfxCrowdCheer == null || Time.unscaledTime - lastCrowdCheerTime < 1.05f)
            {
                return;
            }
            lastCrowdCheerTime = Time.unscaledTime;
            PlayCrowdSFX(sfxCrowdCheer, volumeScale, 0.06f);
        }

        public void PlayCrowdGasp(float volumeScale = 0.82f)
        {
            if (sfxCrowdGasp == null || Time.unscaledTime - lastCrowdGaspTime < 0.75f)
            {
                return;
            }
            lastCrowdGaspTime = Time.unscaledTime;
            PlayCrowdSFX(sfxCrowdGasp, volumeScale, 0.08f);
        }

        public void PlayCrowdCluck(bool isShout)
        {
            if (sfxChickenClucks == null || sfxChickenClucks.Length == 0)
            {
                return;
            }

            float minGap = isShout ? 0.35f : 0.65f;
            if (Time.unscaledTime - lastCluckTime < minGap)
            {
                return;
            }

            lastCluckTime = Time.unscaledTime;
            AudioClip clip = sfxChickenClucks[Random.Range(0, sfxChickenClucks.Length)];
            float vol = isShout ? 0.56f : 0.34f;
            PlayCrowdSFX(clip, vol, 0.18f);
        }

        public void PlaySFX(AudioClip clip, float volumeScale = 1f, float pitchJitter = 0.05f)
        {
            EnsureAudioSources();
            if (sfxSource == null || clip == null)
            {
                return;
            }

            sfxSource.pitch = pitchJitter > 0f
                ? 1f + Random.Range(-pitchJitter, pitchJitter)
                : 1f;
            sfxSource.PlayOneShot(clip, Mathf.Clamp01(sfxVolume * volumeScale));
        }

        private void PlayCrowdSFX(AudioClip clip, float volumeScale, float pitchJitter)
        {
            EnsureAudioSources();
            if (crowdSfxSource == null || clip == null)
            {
                return;
            }

            crowdSfxSource.pitch = pitchJitter > 0f
                ? 1f + Random.Range(-pitchJitter, pitchJitter)
                : 1f;
            crowdSfxSource.PlayOneShot(clip, Mathf.Clamp01(crowdVolume * volumeScale));
        }

        public void SetBgmVolume(float volume)
        {
            bgmVolume = Mathf.Clamp01(volume);
            if (bgmSource != null)
            {
                bgmSource.volume = bgmVolume;
            }
        }

        public void SetAmbienceVolume(float volume)
        {
            ambienceVolume = Mathf.Clamp01(volume);
            if (ambienceSource != null)
            {
                ambienceSource.volume = ambienceVolume;
            }
        }

        public void SetSfxVolume(float volume)
        {
            sfxVolume = Mathf.Clamp01(volume);
        }

        private void AdoptMissingClipsFrom(AudioManager other)
        {
            if (other == null) return;
            if (bgmMainMenu == null) bgmMainMenu = other.bgmMainMenu;
            if (bgmArenaLoop == null) bgmArenaLoop = other.bgmArenaLoop;
            if (ambienceColosseumLoop == null) ambienceColosseumLoop = other.ambienceColosseumLoop;
            if (sfxPeckSwing == null) sfxPeckSwing = other.sfxPeckSwing;
            if (sfxJumpKickSwing == null) sfxJumpKickSwing = other.sfxJumpKickSwing;
            if (sfxAirKick == null) sfxAirKick = other.sfxAirKick;
            if (sfxHit == null) sfxHit = other.sfxHit;
            if (sfxHitHeavy == null) sfxHitHeavy = other.sfxHitHeavy;
            if (sfxBlock == null) sfxBlock = other.sfxBlock;
            if (sfxGuardBreak == null) sfxGuardBreak = other.sfxGuardBreak;
            if (sfxDash == null) sfxDash = other.sfxDash;
            if (sfxJump == null) sfxJump = other.sfxJump;
            if (sfxWingFlutter == null) sfxWingFlutter = other.sfxWingFlutter;
            if (sfxFootstepSand == null) sfxFootstepSand = other.sfxFootstepSand;
            if (sfxBossShockwave == null) sfxBossShockwave = other.sfxBossShockwave;
            if (sfxEggAimLock == null) sfxEggAimLock = other.sfxEggAimLock;
            if (sfxEggFire == null) sfxEggFire = other.sfxEggFire;
            if (sfxEggSplat == null) sfxEggSplat = other.sfxEggSplat;
            if (sfxCountdownBeep == null) sfxCountdownBeep = other.sfxCountdownBeep;
            if (sfxFightHorn == null) sfxFightHorn = other.sfxFightHorn;
            if (sfxLevelUp == null) sfxLevelUp = other.sfxLevelUp;
            if (sfxPlayerKO == null) sfxPlayerKO = other.sfxPlayerKO;
            if (sfxBossPhase2 == null) sfxBossPhase2 = other.sfxBossPhase2;
            if (sfxVictory == null) sfxVictory = other.sfxVictory;
            if (sfxButtonClick == null) sfxButtonClick = other.sfxButtonClick;
            if (sfxCrowdCheer == null) sfxCrowdCheer = other.sfxCrowdCheer;
            if (sfxCrowdGasp == null) sfxCrowdGasp = other.sfxCrowdGasp;
            if ((sfxChickenClucks == null || sfxChickenClucks.Length == 0) && other.sfxChickenClucks != null)
            {
                sfxChickenClucks = other.sfxChickenClucks;
            }
        }

        private void EnsureAudioSources()
        {
            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
                bgmSource.playOnAwake = false;
                bgmSource.loop = true;
                bgmSource.spatialBlend = 0f;
                bgmSource.volume = bgmVolume;
            }

            if (ambienceSource == null)
            {
                ambienceSource = gameObject.AddComponent<AudioSource>();
                ambienceSource.playOnAwake = false;
                ambienceSource.loop = true;
                ambienceSource.spatialBlend = 0f;
                ambienceSource.volume = ambienceVolume;
            }

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                sfxSource.loop = false;
                sfxSource.spatialBlend = 0f;
                sfxSource.volume = sfxVolume;
            }

            if (crowdSfxSource == null)
            {
                crowdSfxSource = gameObject.AddComponent<AudioSource>();
                crowdSfxSource.playOnAwake = false;
                crowdSfxSource.loop = false;
                crowdSfxSource.spatialBlend = 0f;
                crowdSfxSource.volume = crowdVolume;
            }
        }
    }
}
