using UnityEditor;
using UnityEngine;

namespace TeknofestSimulasyon.Editor
{
    public class AracInsaEt : EditorWindow
    {
        // İstenen Birebir Gerçek Ölçüler (Metre cinsinden: 240cm x 140cm x 120cm)
        private const float HedefUzunluk = 2.40f;
        private const float HedefGenislik = 1.40f;
        private const float HedefYukseklik = 1.20f;

        [MenuItem("Teknofest/Secili 3D Modeli Robotaksi Yap (240x140x120)")]
        public static void SeciliModeliHazirla()
        {
            GameObject seciliModel = Selection.activeGameObject;
            if (seciliModel == null)
            {
                EditorUtility.DisplayDialog(
                    "Model Seçilmedi",
                    "Lütfen önce Project klasöründen sahneye sürüklediğiniz 3D araba modeline (Hierarchy penceresinden) tıklayıp seçin, ardından bu menüyü çalıştırın.",
                    "Tamam"
                );
                return;
            }

            // Eski prototip varsa temizle
            GameObject eskiPrototip = GameObject.Find("Teknofest_Retro_Robotaksi");
            if (eskiPrototip != null) DestroyImmediate(eskiPrototip);

            // 1. Ana Fizik ve Kontrol Kök Objesi
            GameObject aracRoot = new GameObject("Teknofest_Robotaksi_Ana");
            Undo.RegisterCreatedObjectUndo(aracRoot, "Hazir Modeli Robotaksi Yap");
            aracRoot.transform.position = new Vector3(-12f, 0.05f, -32f); // Parkur başlangıç noktası

            Rigidbody rb = aracRoot.AddComponent<Rigidbody>();
            rb.mass = 180f;
            rb.centerOfMass = new Vector3(0f, 0.35f, 0f);
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            // 2. Seçili 3D Modelin Mevcut Sınırlarını (Bounds) Ölç ve 2.40 x 1.40 x 1.20m'ye Ölçekle
            GameObject modelKopya = Instantiate(seciliModel);
            modelKopya.name = "3D_Kaporta_Modeli";
            modelKopya.transform.SetParent(aracRoot.transform);
            modelKopya.transform.localPosition = Vector3.zero;
            modelKopya.transform.localRotation = Quaternion.identity;
            modelKopya.transform.localScale = Vector3.one;

            Bounds mevcutSinir = HesaplaToplamBounds(modelKopya);
            if (mevcutSinir.size.x > 0.001f && mevcutSinir.size.y > 0.001f && mevcutSinir.size.z > 0.001f)
            {
                // Modelin uzun ekseni X mi Z mi otomatik tespit et (Araba önü +Z bakmalı)
                if (mevcutSinir.size.x > mevcutSinir.size.z)
                {
                    modelKopya.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    mevcutSinir = HesaplaToplamBounds(modelKopya);
                }

                float olcekX = HedefGenislik / mevcutSinir.size.x;
                float olcekY = HedefYukseklik / mevcutSinir.size.y;
                float olcekZ = HedefUzunluk / mevcutSinir.size.z;

                modelKopya.transform.localScale = new Vector3(olcekX, olcekY, olcekZ);

                // Modelin alt tekerlek tabanını tam Y = 0 zeminine oturt ve X-Z merkezle
                Bounds yeniSinir = HesaplaToplamBounds(modelKopya);
                Vector3 merkezFark = aracRoot.transform.position - yeniSinir.center;
                float tabanY = aracRoot.transform.position.y - yeniSinir.min.y;
                modelKopya.transform.position += new Vector3(merkezFark.x, tabanY, merkezFark.z);
            }

            // 3. Gövde Çarpışma Kutusu (BoxCollider - Tekerleklerin yere değmesi için yerden 22cm yukarıda başlar)
            BoxCollider govdeCollider = aracRoot.AddComponent<BoxCollider>();
            govdeCollider.center = new Vector3(0f, 0.65f, 0f);
            govdeCollider.size = new Vector3(1.25f, 0.78f, 2.25f);

            // 4. 4 Adet WheelCollider (2.40m x 1.40m ölçülerine tam uyumlu aks mesafesi)
            GameObject wcGrup = new GameObject("Wheel_Colliders");
            wcGrup.transform.SetParent(aracRoot.transform);
            wcGrup.transform.localPosition = Vector3.zero;

            float tekerlekYaricap = 0.27f;
            float aksX = 0.56f;
            float aksZ = 0.74f;

            WheelColliderEkle(wcGrup.transform, "WC_On_Sol", new Vector3(-aksX, tekerlekYaricap, aksZ), tekerlekYaricap);
            WheelColliderEkle(wcGrup.transform, "WC_On_Sag", new Vector3(aksX, tekerlekYaricap, aksZ), tekerlekYaricap);
            WheelColliderEkle(wcGrup.transform, "WC_Arka_Sol", new Vector3(-aksX, tekerlekYaricap, -aksZ), tekerlekYaricap);
            WheelColliderEkle(wcGrup.transform, "WC_Arka_Sag", new Vector3(aksX, tekerlekYaricap, -aksZ), tekerlekYaricap);

            // 5. Otonom Sürüş Ön Kamerası (Tam 1.05m yükseklikte, ön cam hizasında)
            GameObject camObj = new GameObject("Otonom_On_Kamera");
            camObj.transform.SetParent(aracRoot.transform);
            camObj.transform.localPosition = new Vector3(0f, 1.05f, 0.45f);
            camObj.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 75f;
            cam.nearClipPlane = 0.1f;

            // Orijinal ham kopyayı sahneden gizle
            seciliModel.SetActive(false);

            Selection.activeGameObject = aracRoot;
            SceneView.lastActiveSceneView?.FrameSelected();

            EditorUtility.DisplayDialog(
                "Hazır Model Entegre Edildi!",
                "Videodaki 3D araba modeliniz tam 240 cm x 140 cm x 120 cm ölçülerine ölçeklendi ve üzerine tekerlek fiziği + otonom ön kamera eklendi!",
                "Süper!"
            );
        }

        private static Bounds HesaplaToplamBounds(GameObject obj)
        {
            Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(obj.transform.position, Vector3.zero);

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);
            return b;
        }

        private static void WheelColliderEkle(Transform parent, string ad, Vector3 lokalPos, float yaricap)
        {
            GameObject obj = new GameObject(ad);
            obj.transform.SetParent(parent);
            obj.transform.localPosition = lokalPos;

            WheelCollider wc = obj.AddComponent<WheelCollider>();
            wc.radius = yaricap;
            wc.suspensionDistance = 0.08f;
            JointSpring s = wc.suspensionSpring;
            s.spring = 18000f;
            s.damper = 2500f;
            wc.suspensionSpring = s;
        }
    }
}