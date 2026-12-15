using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MusicPlayback : MonoBehaviour
{
    [SerializeField] private AudioClip courtyardBeat;

    private AudioSource audioSource;
    private AudioClip warehouseBeat;
    private bool warehouseLoop;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        warehouseBeat = audioSource.clip;
        warehouseLoop = audioSource.loop;
    }

    [ContextMenu("Play Beat")]
    public void PlayBeat()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        audioSource.clip = warehouseBeat;
        audioSource.loop = warehouseLoop;
        audioSource.Play();
    }

    public void PlayCourtyardBeat()
    {
        if (!Application.isPlaying || courtyardBeat == null)
        {
            return;
        }

        audioSource.clip = courtyardBeat;
        audioSource.loop = true;
        audioSource.Play();
    }
}
