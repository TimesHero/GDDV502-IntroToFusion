using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class ShotTracerView : MonoBehaviour
{
    [SerializeField] private float visibleSeconds = 0.08f;
    private LineRenderer line;
    private float hideAt;

    private void Awake()
    {
        line = GetComponent<LineRenderer>();

        line.useWorldSpace = true;
        line.positionCount = 2;
        line.enabled = false;
    }

    
    public void Show(Vector2 origin, Vector2 end, int hitKind)
    {
        Color colour = hitKind ==2 ? Color.red :
            hitKind == 1 ? Color.yellow :
            Color.white;

            line.startColor = colour;
            line.endColor = colour;

            line.SetPosition(0, new Vector3(origin.x, origin.y, 0f));
            line.SetPosition(1, new Vector3(end.x, end.y, 0f));

            line.enabled = true;

            hideAt = Time.unscaledTime + visibleSeconds;
    }

    private void Update()
    {
        if (line.enabled && Time.unscaledTime >= hideAt)
        {
            line.enabled = false;
        }
    }

}
