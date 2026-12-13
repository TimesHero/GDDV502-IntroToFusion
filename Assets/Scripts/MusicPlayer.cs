using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MusicPlayer : MonoBehaviour
{
    [SerializeField] private AudioClip[] mainMenuTracks;
    [SerializeField] private AudioClip[] lobbyTracks;
    [SerializeField] private AudioClip[] matchTracks;

    [SerializeField] private MatchState match; //leave empty on main menu

    private AudioSource source;
    private bool playingMatchMusic;

    private void Awake()
    {
        source = GetComponent<AudioSource>();

        source.loop = false;

        PlayRandom(CurrentTracks());
    }

    private void Update()
    {
        //check before reading networked value so spawned match doesn't error
        bool matchRunning = match != null 
            && match.Object != null && match.Object.IsValid
            && match.Phase == MatchPhase.Playing;

        //switch tracks when match starts/ends
        if (matchRunning != playingMatchMusic)
        {
            playingMatchMusic = matchRunning;
            PlayRandom(CurrentTracks ());
            return;
        }

        //Track finished, play another
        if (!source.isPlaying)
            PlayRandom(CurrentTracks());
    }

    private AudioClip[] CurrentTracks()
    {
        if (match == null) return mainMenuTracks;

        return playingMatchMusic ? matchTracks : lobbyTracks;
    }

    private void PlayRandom(AudioClip[] tracks)
    {
        if (tracks.Length == 0) return;

        source.clip = tracks[Random.Range(0, tracks.Length)];
        source.Play();
    }
}
