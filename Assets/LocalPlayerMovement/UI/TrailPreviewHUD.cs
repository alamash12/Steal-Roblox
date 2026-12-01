using UnityEngine;
using UnityEngine.UI;
using StealRoblox.Movement;
namespace StealRoblox.UI
{
    public sealed class TrailPreviewHUD : MonoBehaviour
    {
        [SerializeField] private RawImage previewImage;
        [SerializeField] private GameObject previewPrefab;
        private GameObject rig;
        private LocalTrailPreview preview;
        private Camera previewCamera;
        private RenderTexture texture;
        private TrailShopItem displayed;
        public void Show(TrailShopItem item)
        {
            if (previewImage == null || previewPrefab == null) return;
            previewImage.gameObject.SetActive(item != null);
            if (item == null)
            {
                displayed = null;
                if (rig != null) rig.SetActive(false);
                return;
            }
            if (rig == null)
            {
                rig = Instantiate(previewPrefab, new Vector3(10000f, 10000f, 10000f), Quaternion.identity);
                rig.name = "TrailPopupPreview";
                foreach (var t in rig.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 31;
                preview = rig.GetComponent<LocalTrailPreview>();
                preview.SetPresentationMode(true);
                var cameraObject = new GameObject("PreviewCamera");
                cameraObject.transform.SetParent(rig.transform, false);
                cameraObject.transform.localPosition = new Vector3(0f, 3f, -8f);
                cameraObject.transform.LookAt(rig.transform.position + new Vector3(0f, 1.8f, 0f));
                previewCamera = cameraObject.AddComponent<Camera>();
                previewCamera.clearFlags = CameraClearFlags.SolidColor;
                previewCamera.backgroundColor = new Color(0.055f, 0.035f, 0.025f, 1f);
                previewCamera.orthographic = true;
                previewCamera.orthographicSize = 3.25f;
                previewCamera.nearClipPlane = 0.1f;
                previewCamera.farClipPlane = 25f;
                previewCamera.cullingMask = 1 << 31;
                texture = new RenderTexture(512, 512, 24);
                texture.name = "TrailShopPreview"; texture.Create();
                previewCamera.targetTexture = texture; previewImage.texture = texture;
            }
            rig.SetActive(true);
            if (displayed != item) { preview.SetItem(item); displayed = item; }
        }
        private void OnDisable()
        {
            if (previewImage != null) { previewImage.texture = null; previewImage.gameObject.SetActive(false); }
            if (previewCamera != null) previewCamera.targetTexture = null;
            if (rig != null) Destroy(rig);
            if (texture != null) { texture.Release(); Destroy(texture); }
            rig = null; preview = null; previewCamera = null; texture = null; displayed = null;
        }
    }
}