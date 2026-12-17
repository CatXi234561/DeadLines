using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

/// <summary>
/// Vibrate the XR Controller
/// </summary>
public class VibrateController : MonoBehaviour
{
    public float strongVibrate = 0.75f;
    public float weakVibrate = 0.25f;

    [SerializeField] private HapticImpulsePlayer hapticPlayer;

    private XRController controller = null;

    private void Awake()
    {
        controller = GetComponent<XRController>();
    }

    public void Vibrate(float amplitude, float duration)
    {
        if (hapticPlayer != null)
            hapticPlayer.SendHapticImpulse(amplitude, duration);
        else if (controller != null)
            controller.SendHapticImpulse(amplitude, duration);
    }

    public void VibrateWeak(float duration)
    {
        Vibrate(weakVibrate, duration);
    }

    public void VibrateStrong(float duration)
    {
        Vibrate(strongVibrate, duration);
    }
}
