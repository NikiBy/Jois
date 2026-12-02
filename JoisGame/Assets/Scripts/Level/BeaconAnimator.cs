using UnityEngine;

namespace Jois.Level
{
    public class BeaconAnimator : MonoBehaviour
    {
        [SerializeField] private float rotateSpeed = 90f;
        [SerializeField] private float bobAmplitude = 0.08f;
        [SerializeField] private float bobFrequency = 2.2f;

        private Vector3 baseLocalPos;

        private void Start()
        {
            baseLocalPos = transform.localPosition;
        }

        private void OnEnable()
        {
            if (baseLocalPos != Vector3.zero)
            {
                transform.localPosition = baseLocalPos;
            }
        }

        private void Update()
        {
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.Self);

            Vector3 pos = baseLocalPos;
            pos.y += Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
            transform.localPosition = pos;
        }
    }
}
