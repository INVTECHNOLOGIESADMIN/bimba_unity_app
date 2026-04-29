using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class StopSurfaceTracking : MonoBehaviour
{
    public void StopTracking()
    {
        // Stop Plane Detection
        ARPlaneManager planeManager = FindFirstObjectByType<ARPlaneManager>();
        if (planeManager != null)
        {
            planeManager.enabled = false;

            foreach (var plane in planeManager.trackables)
            {
                plane.gameObject.SetActive(false);
            }
        }

        // Stop Feature Points
        ARPointCloudManager pointManager = FindFirstObjectByType<ARPointCloudManager>();
        if (pointManager != null)
        {
            pointManager.enabled = false;

            foreach (var point in pointManager.trackables)
            {
                point.gameObject.SetActive(false);
            }
        }

        Debug.Log("Surface Detection Stopped");
    }
}
