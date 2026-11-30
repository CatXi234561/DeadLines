using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Meta;

public class FIXFPS : MonoBehaviour
{
    [SerializeField] private const int TargetFrameRate = 90;
    [SerializeField] private const int MinimumFrameRate = 72;

    private IEnumerator Start()
    {
        Application.targetFrameRate = TargetFrameRate;

        var displays = new List<XRDisplaySubsystem>();
        float deadline = Time.realtimeSinceStartup + 5f;
        while (Time.realtimeSinceStartup < deadline)
        {
            SubsystemManager.GetSubsystems(displays);
            foreach (var display in displays)
            {
                if (display.running
                    && OpenXRRuntime.IsExtensionEnabled("XR_FB_display_refresh_rate")
                    && RequestRefreshRate(display))
                    yield break;
            }

            yield return new WaitForSecondsRealtime(0.25f);
        }

        Debug.LogWarning("OpenXR did not accept a display refresh rate between 72 and 90 Hz.", this);
    }

    private static bool RequestRefreshRate(XRDisplaySubsystem display)
    {
        if (!display.TryGetSupportedDisplayRefreshRates(Allocator.Temp, out var rates))
            return false;

        float upperLimit = TargetFrameRate + 0.1f;
        while (upperLimit >= MinimumFrameRate - 0.1f)
        {
            float bestRate = 0f;
            foreach (float rate in rates)
            {
                if (rate >= MinimumFrameRate - 0.1f && rate < upperLimit && rate > bestRate)
                    bestRate = rate;
            }

            if (bestRate == 0f)
                return false;

            if (display.TryRequestDisplayRefreshRate(bestRate))
            {
                Debug.Log($"OpenXR accepted the request for {bestRate:0.##} Hz.");
                return true;
            }

            upperLimit = bestRate;
        }

        return false;
    }
}
