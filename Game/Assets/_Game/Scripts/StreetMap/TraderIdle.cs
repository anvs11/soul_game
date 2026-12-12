using UnityEngine;

namespace Game.StreetMap
{
    internal sealed class TraderIdle : MonoBehaviour
    {
        private Vector3 size;
        private void Awake() => size = transform.localScale;
        private void Update() => transform.localScale = new Vector3(size.x,size.y*(1+.035f*Mathf.Sin(Time.time*3)),1);
    }
}
