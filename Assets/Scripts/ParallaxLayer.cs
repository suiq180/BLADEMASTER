using UnityEngine;

public class ParallaxLayer : MonoBehaviour
{
    [SerializeField] private float parallaxFactor = 0.5f;

    public void SetParallaxFactor(float factor) => parallaxFactor = factor;

    private Transform _cam;
    private float _previousCamX;

    void Start()
    {
        _cam = Camera.main.transform;
        _previousCamX = _cam.position.x;
    }

    void LateUpdate()
    {
        float deltaX = _cam.position.x - _previousCamX;
        transform.position += new Vector3(deltaX * parallaxFactor, 0, 0);
        _previousCamX = _cam.position.x;
    }
}