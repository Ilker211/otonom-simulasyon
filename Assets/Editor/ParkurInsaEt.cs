using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TeknofestSimulasyon.Editor
{
    public class ParkurInsaEt : EditorWindow
    {
        private const string RootGameObjectName = "Teknofest_Parkur";
        private const string AssetFolder = "Assets/TeknofestParkur";
        private const string MatFolder = AssetFolder + "/Materials";
        private const string TexFolder = AssetFolder + "/Textures";

        // Yol ve Bordür Parametreleri
        private const float RoadWidth = 8.0f;
        private const float CurbWidth = 0.35f;
        private const float CurbHeight = 0.22f;
        private const float CurbLength = 1.15f;

        // Materyal Referansları
        private static Material matAsfalt;
        private static Material matAdaZemin;
        private static Material matSeritBeyaz;
        private static Material matBordurSiyah;
        private static Material matBordurBeyaz;
        private static Material matTunelKemer;
        private static Material matTunelIc;
        private static Material matTunelLamba;
        private static Material matMetalDirek;
        private static Material matTabelaArka;

        // Tabela Materyalleri
        private static Material matTabelaDur;
        private static Material matTabelaDonerKavsak;
        private static Material matTabelaHiz30;
        private static Material matTabelaTunel;
        private static Material matTabelaMecburiYon;

        [MenuItem("Teknofest/Parkuru Olustur")]
        public static void ParkuruOlusturMenu()
        {
            GameObject existing = GameObject.Find(RootGameObjectName);
            if (existing != null)
            {
                bool answer = EditorUtility.DisplayDialog(
                    "Mevcut Parkur Bulundu",
                    "Sahnede zaten bir '" + RootGameObjectName + "' objesi var. Silinip yeniden oluşturulsun mu?",
                    "Evet (Yeniden İnşa Et)",
                    "İptal"
                );

                if (!answer) return;
                Undo.DestroyObjectImmediate(existing);
            }

            KlasorleriVeMateryalleriHazirla();

            GameObject parkurRoot = new GameObject(RootGameObjectName);
            Undo.RegisterCreatedObjectUndo(parkurRoot, "Teknofest Parkurunu Olustur");

            // Alt gruplar
            GameObject zeminGrup = YeniAltGrup(parkurRoot, "00_Ana_Asfalt_Zemin");
            GameObject adalarGrup = YeniAltGrup(parkurRoot, "01_Ada_Bloklari");
            GameObject donerKavsakGrup = YeniAltGrup(parkurRoot, "02_Doner_Kavsak");
            GameObject seritlerGrup = YeniAltGrup(parkurRoot, "03_Serit_Cizgileri");
            GameObject bordurlerGrup = YeniAltGrup(parkurRoot, "04_Bordur_Taslari");
            GameObject tunelGrup = YeniAltGrup(parkurRoot, "05_Kemer_Tunel");
            GameObject tabelalarGrup = YeniAltGrup(parkurRoot, "06_Trafik_Tabelalari");

            // 1. Kesintisiz Ana Asfalt Zemin (Tüm yol ağı tek parça pürüzsüz zemin)
            AnaAsfaltZeminInsaEt(zeminGrup);

            // 2. Görseldeki 9 Ada Bloğu (Pahlı köşeler, park cebi ve döner kavşak oyuntuları dahil)
            GorselAdalariInsaEt(adalarGrup, bordurlerGrup);

            // 3. Sol Üstteki Dairesel Döner Kavşak Adası
            DonerKavsakInsaEt(donerKavsakGrup, bordurlerGrup, new Vector2(-12f, 22f), 4.6f);

            // 4. Dış Çevre Bordürleri
            DisCevreBordurleriInsaEt(bordurlerGrup);

            // 5. Kesikli Beyaz Şerit Çizgileri ve Kavşak Durma Çizgileri
            SeritleriInsaEt(seritlerGrup);

            // 6. Sağ Orta Yoldaki Yarım Silindir Kemer Tünel (Görseldeki Pembe/Mor Kemer)
            YarimSilindirTunelInsaEt(tunelGrup, new Vector3(14f, 0f, 3f), 4.2f, 15.0f);

            // 7. Görseldeki Konumlara Trafik Tabelaları ve Park Bariyeri
            TabelalariYerlestir(tabelalarGrup);

            Selection.activeGameObject = parkurRoot;
            SceneView.lastActiveSceneView?.FrameSelected();

            EditorUtility.DisplayDialog(
                "İşlem Tamamlandı",
                "Gönderdiğiniz görseldeki Teknofest parkuru tüm detaylarıyla oluşturuldu!\n\n" +
                "• 3x3 Izgara Yol Ağı & Pahlı Ada Blokları\n" +
                "• Sol Üst Dairesel Döner Kavşak & Siyah-Beyaz Bordürler\n" +
                "• Sağ Orta Yol Üzerinde Yarım Silindir Kemer Tünel\n" +
                "• Kesikli Şerit Çizgileri ve Kavşak Tabelaları",
                "Harika!"
            );
        }

        [MenuItem("Teknofest/Parkuru Temizle")]
        public static void ParkuruTemizleMenu()
        {
            GameObject existing = GameObject.Find(RootGameObjectName);
            if (existing != null)
            {
                if (EditorUtility.DisplayDialog("Parkuru Temizle", "Sahnede bulunan '" + RootGameObjectName + "' silinsin mi?", "Evet", "Hayır"))
                {
                    Undo.DestroyObjectImmediate(existing);
                }
            }
            else
            {
                EditorUtility.DisplayDialog("Bilgi", "Sahnede '" + RootGameObjectName + "' bulunamadı.", "Tamam");
            }
        }

        #region Klasör ve URP Materyal Yönetimi

        private static void KlasorleriVeMateryalleriHazirla()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TeknofestParkur"))
                AssetDatabase.CreateFolder("Assets", "TeknofestParkur");

            if (!AssetDatabase.IsValidFolder(MatFolder))
                AssetDatabase.CreateFolder("Assets/TeknofestParkur", "Materials");

            if (!AssetDatabase.IsValidFolder(TexFolder))
                AssetDatabase.CreateFolder("Assets/TeknofestParkur", "Textures");

            Shader urpLitShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            matAsfalt = GetOrCreateMaterial("Mat_Asfalt", urpLitShader, new Color(0.14f, 0.14f, 0.15f), 0.15f, 0.0f);
            matAdaZemin = GetOrCreateMaterial("Mat_AdaZemin", urpLitShader, new Color(0.28f, 0.29f, 0.31f), 0.10f, 0.0f);
            matSeritBeyaz = GetOrCreateMaterial("Mat_SeritBeyaz", urpLitShader, new Color(0.96f, 0.96f, 0.96f), 0.1f, 0.0f);
            matBordurSiyah = GetOrCreateMaterial("Mat_BordurSiyah", urpLitShader, new Color(0.10f, 0.10f, 0.11f), 0.25f, 0.0f);
            matBordurBeyaz = GetOrCreateMaterial("Mat_BordurBeyaz", urpLitShader, new Color(0.94f, 0.94f, 0.94f), 0.25f, 0.0f);
            matTunelKemer = GetOrCreateMaterial("Mat_TunelKemer", urpLitShader, new Color(0.92f, 0.56f, 0.92f), 0.35f, 0.05f);
            matTunelIc = GetOrCreateMaterial("Mat_TunelIc", urpLitShader, new Color(0.82f, 0.45f, 0.85f), 0.20f, 0.0f);
            matMetalDirek = GetOrCreateMaterial("Mat_MetalDirek", urpLitShader, new Color(0.75f, 0.77f, 0.80f), 0.65f, 0.85f);
            matTabelaArka = GetOrCreateMaterial("Mat_TabelaArka", urpLitShader, new Color(0.42f, 0.44f, 0.46f), 0.4f, 0.5f);
            matTunelLamba = GetOrCreateMaterial("Mat_TunelLamba", urpLitShader, new Color(1.0f, 0.96f, 0.85f), 0.8f, 0.0f, true, new Color(1.0f, 0.92f, 0.80f) * 2.0f);

            // Tabela Dokuları
            Texture2D texDur = GetOrCreateSignTexture("Tex_Tabela_Dur", CreateDurTexture);
            Texture2D texDonerKavsak = GetOrCreateSignTexture("Tex_Tabela_DonerKavsak", CreateDonerKavsakTexture);
            Texture2D texHiz30 = GetOrCreateSignTexture("Tex_Tabela_Hiz30", () => CreateHizLimitTexture(30));
            Texture2D texTunel = GetOrCreateSignTexture("Tex_Tabela_Tunel", CreateTunelTexture);
            Texture2D texMecburi = GetOrCreateSignTexture("Tex_Tabela_MecburiYon", CreateMecburiYonTexture);

            matTabelaDur = GetOrCreateMaterialWithTexture("Mat_Tabela_Dur", urpLitShader, texDur);
            matTabelaDonerKavsak = GetOrCreateMaterialWithTexture("Mat_Tabela_DonerKavsak", urpLitShader, texDonerKavsak);
            matTabelaHiz30 = GetOrCreateMaterialWithTexture("Mat_Tabela_Hiz30", urpLitShader, texHiz30);
            matTabelaTunel = GetOrCreateMaterialWithTexture("Mat_Tabela_Tunel", urpLitShader, texTunel);
            matTabelaMecburiYon = GetOrCreateMaterialWithTexture("Mat_Tabela_MecburiYon", urpLitShader, texMecburi);

            AssetDatabase.SaveAssets();
        }

        private static Material GetOrCreateMaterial(string matName, Shader shader, Color color, float smoothness, float metallic, bool emissive = false, Color emissiveColor = default)
        {
            string path = $"{MatFolder}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            mat.SetColor("_Color", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Glossiness", smoothness);
            mat.SetFloat("_Metallic", metallic);

            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissiveColor);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateMaterialWithTexture(string matName, Shader shader, Texture2D texture)
        {
            string path = $"{MatFolder}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.shader = shader;
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_Color", Color.white);
            mat.SetTexture("_BaseMap", texture);
            mat.SetTexture("_MainTex", texture);
            mat.SetFloat("_Smoothness", 0.3f);
            mat.SetFloat("_Metallic", 0.05f);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D GetOrCreateSignTexture(string texName, System.Func<Texture2D> generator)
        {
            string path = $"{TexFolder}/{texName}.png";
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null)
            {
                tex = generator();
                byte[] bytes = tex.EncodeToPNG();
                File.WriteAllBytes(path, bytes);
                AssetDatabase.ImportAsset(path);

                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.SaveAndReimport();
                }

                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            return tex;
        }

        #endregion

        #region Görseldeki 3x3 Izgara Parkur İnşası

        private static void AnaAsfaltZeminInsaEt(GameObject parent)
        {
            GameObject zemin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            zemin.name = "Asfalt_Ana_Taban";
            zemin.transform.SetParent(parent.transform);
            zemin.transform.position = new Vector3(0f, -0.1f, 0f);
            zemin.transform.localScale = new Vector3(92f, 0.2f, 92f);
            zemin.GetComponent<MeshRenderer>().sharedMaterial = matAsfalt;
        }

        private static void GorselAdalariInsaEt(GameObject adalarParent, GameObject bordurlerParent)
        {
            // Yol Koridorları:
            // Dikey Ana Caddeler: X = -12 ve X = 14 (Genişlik 8m)
            // Yatay Ana Caddeler: Z = -14 ve Z = 12 (Genişlik 8m)
            // Sol Dış Koridor: X = -39, Sağ Dış Koridor: X = 39, Alt: Z = -39, Üst: Z = 39

            // 1. SOL ALT ADA (Dikdörtgen)
            PoligonAdaOlustur(adalarParent, bordurlerParent, "Ada_01_Sol_Alt", new List<Vector2>
            {
                new Vector2(-35f, -35f),
                new Vector2(-16f, -35f),
                new Vector2(-16f, -18f),
                new Vector2(-35f, -18f)
            });

            // 2. ORTA ALT ADA (Geniş Kare - Görselde ortadaki büyük ada)
            PoligonAdaOlustur(adalarParent, bordurlerParent, "Ada_02_Orta_Alt", new List<Vector2>
            {
                new Vector2(-8f, -35f),
                new Vector2(10f, -35f),
                new Vector2(10f, -18f),
                new Vector2(-8f, -18f)
            });

            // 3. SAĞ ALT ADA (Kuzey-Güney uzanan ada)
            PoligonAdaOlustur(adalarParent, bordurlerParent, "Ada_03_Sag_Alt", new List<Vector2>
            {
                new Vector2(18f, -35f),
                new Vector2(35f, -35f),
                new Vector2(35f, -18f),
                new Vector2(18f, -18f)
            });

            // 4. SOL ORTA ADA (Sağ üstü döner kavşağa pahlı ve sağ kenarı park cepli girintili ada)
            PoligonAdaOlustur(adalarParent, bordurlerParent, "Ada_04_Sol_Orta_ParkCepli", new List<Vector2>
            {
                new Vector2(-35f, -10f),
                new Vector2(-16f, -10f),
                new Vector2(-16f, -4f),
                new Vector2(-18.5f, -2f), // Park cebi girintisi
                new Vector2(-18.5f, 4f),
                new Vector2(-16f, 6f),
                new Vector2(-16f, 13f),
                new Vector2(-20f, 16f),   // Döner kavşak alt pahı
                new Vector2(-35f, 16f)
            });

            // 5. ORTA ADA (Tünelin solundaki, sol üstü döner kavşak için kavisli/pahlı ada)
            PoligonAdaOlustur(adalarParent, bordurlerParent, "Ada_05_Orta_Merkez", new List<Vector2>
            {
                new Vector2(-8f, -10f),
                new Vector2(9.2f, -10f),  // Tünel sol boşluğu için hafif daraltılmış
                new Vector2(9.2f, 12f),
                new Vector2(-3f, 12f),
                new Vector2(-7f, 15f),    // Döner kavşak sağ alt pahı
                new Vector2(-8f, 12f)
            });

            // 6. SAĞ ORTA ADA (Tünelin sağındaki ada)
            PoligonAdaOlustur(adalarParent, bordurlerParent, "Ada_06_Sag_Orta", new List<Vector2>
            {
                new Vector2(18.8f, -10f),
                new Vector2(35f, -10f),
                new Vector2(35f, 12f),
                new Vector2(18.8f, 12f)
            });

            // 7. SOL ÜST ADA (Döner kavşak sol üst pahlı)
            PoligonAdaOlustur(adalarParent, bordurlerParent, "Ada_07_Sol_Ust", new List<Vector2>
            {
                new Vector2(-35f, 22f),
                new Vector2(-20f, 22f),
                new Vector2(-17f, 28f),   // Döner kavşak sol üst pahı
                new Vector2(-17f, 35f),
                new Vector2(-35f, 35f)
            });

            // 8. ORTA ÜST ADA (Döner kavşak sağ üst pahlı)
            PoligonAdaOlustur(adalarParent, bordurlerParent, "Ada_08_Orta_Ust", new List<Vector2>
            {
                new Vector2(-7f, 28f),
                new Vector2(-3f, 22f),
                new Vector2(10f, 22f),
                new Vector2(10f, 35f),
                new Vector2(-7f, 35f)
            });

            // 9. SAĞ ÜST ADA
            PoligonAdaOlustur(adalarParent, bordurlerParent, "Ada_09_Sag_Ust", new List<Vector2>
            {
                new Vector2(18f, 20f),
                new Vector2(35f, 20f),
                new Vector2(35f, 35f),
                new Vector2(18f, 35f)
            });
        }

        private static void PoligonAdaOlustur(GameObject adalarParent, GameObject bordurlerParent, string isim, List<Vector2> noktalar)
        {
            // Saat yönünün tersine (CCW) sıralama garantisi (Üst yüzey normalinin +Y bakması için)
            float signedArea = 0f;
            for (int i = 0; i < noktalar.Count; i++)
            {
                Vector2 p1 = noktalar[i];
                Vector2 p2 = noktalar[(i + 1) % noktalar.Count];
                signedArea += (p2.x - p1.x) * (p2.y + p1.y);
            }
            if (signedArea > 0f) noktalar.Reverse();

            GameObject adaObj = new GameObject(isim);
            adaObj.transform.SetParent(adalarParent.transform);
            adaObj.transform.position = new Vector3(0f, 0.08f, 0f);

            MeshFilter mf = adaObj.AddComponent<MeshFilter>();
            MeshRenderer mr = adaObj.AddComponent<MeshRenderer>();
            MeshCollider mc = adaObj.AddComponent<MeshCollider>();

            Mesh mesh = PoligonMeshOlustur(noktalar);
            mf.sharedMesh = mesh;
            mc.sharedMesh = mesh;
            mr.sharedMaterial = matAdaZemin;

            // Adanın tüm kenarlarını siyah-beyaz bordür taşlarıyla çevrele
            GameObject adaBordurGrup = YeniAltGrup(bordurlerParent, $"{isim}_Bordurler");
            for (int i = 0; i < noktalar.Count; i++)
            {
                Vector2 p1 = noktalar[i];
                Vector2 p2 = noktalar[(i + 1) % noktalar.Count];
                BordurHattiCiz(adaBordurGrup, new Vector3(p1.x, CurbHeight * 0.5f, p1.y), new Vector3(p2.x, CurbHeight * 0.5f, p2.y));
            }
        }

        private static Mesh PoligonMeshOlustur(List<Vector2> noktalar)
        {
            Mesh mesh = new Mesh();
            int n = noktalar.Count;
            Vector3[] vertices = new Vector3[n];
            Vector2[] uv = new Vector2[n];

            for (int i = 0; i < n; i++)
            {
                vertices[i] = new Vector3(noktalar[i].x, 0f, noktalar[i].y);
                uv[i] = new Vector2(noktalar[i].x * 0.1f, noktalar[i].y * 0.1f);
            }

            // Kulak kırpma (Ear Clipping) üçgenleme algoritması (Konkav poligonlar için tam uyumlu)
            List<int> indices = new List<int>();
            List<int> kalan = new List<int>();
            for (int i = 0; i < n; i++) kalan.Add(i);

            int guvenlik = 0;
            while (kalan.Count > 3 && guvenlik < 500)
            {
                guvenlik++;
                bool kulakBulundu = false;
                for (int i = 0; i < kalan.Count; i++)
                {
                    int prev = kalan[(i - 1 + kalan.Count) % kalan.Count];
                    int curr = kalan[i];
                    int next = kalan[(i + 1) % kalan.Count];

                    Vector2 a = noktalar[prev];
                    Vector2 b = noktalar[curr];
                    Vector2 c = noktalar[next];

                    float cross = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                    if (cross <= 0.001f) continue;

                    bool icindeNoktaVar = false;
                    for (int j = 0; j < kalan.Count; j++)
                    {
                        int testIdx = kalan[j];
                        if (testIdx == prev || testIdx == curr || testIdx == next) continue;
                        if (PointInTriangle(noktalar[testIdx], a, b, c))
                        {
                            icindeNoktaVar = true;
                            break;
                        }
                    }

                    if (!icindeNoktaVar)
                    {
                        // Unity sol-el koordinat sisteminde yukarı (+Y) bakan normal için sıralama: prev, next, curr
                        indices.Add(prev);
                        indices.Add(next);
                        indices.Add(curr);
                        kalan.RemoveAt(i);
                        kulakBulundu = true;
                        break;
                    }
                }
                if (!kulakBulundu) break;
            }

            if (kalan.Count == 3)
            {
                indices.Add(kalan[0]);
                indices.Add(kalan[2]);
                indices.Add(kalan[1]);
            }

            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = indices.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void DonerKavsakInsaEt(GameObject kavsakParent, GameObject bordurParent, Vector2 merkez, float yaricap)
        {
            GameObject ortaAda = new GameObject("Doner_Kavsak_Adasi");
            ortaAda.transform.SetParent(kavsakParent.transform);
            ortaAda.transform.position = new Vector3(merkez.x, 0.08f, merkez.y);

            MeshFilter mf = ortaAda.AddComponent<MeshFilter>();
            MeshRenderer mr = ortaAda.AddComponent<MeshRenderer>();
            MeshCollider mc = ortaAda.AddComponent<MeshCollider>();

            Mesh daireMesh = OlusturDaireMesh(yaricap, 48);
            mf.sharedMesh = daireMesh;
            mc.sharedMesh = daireMesh;
            mr.sharedMaterial = matAdaZemin;

            // Döner kavşak çevresi siyah-beyaz bordür halkası
            GameObject halkaBordur = YeniAltGrup(bordurParent, "Doner_Kavsak_Bordurler");
            int adet = 26;
            for (int i = 0; i < adet; i++)
            {
                float aciRad = (i / (float)adet) * Mathf.PI * 2f;
                float x = merkez.x + Mathf.Sin(aciRad) * yaricap;
                float z = merkez.y + Mathf.Cos(aciRad) * yaricap;

                GameObject tas = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tas.name = $"Kavsak_Bordur_{i}";
                tas.transform.SetParent(halkaBordur.transform);
                tas.transform.position = new Vector3(x, CurbHeight * 0.5f, z);
                tas.transform.rotation = Quaternion.Euler(0f, aciRad * Mathf.Rad2Deg, 0f);
                tas.transform.localScale = new Vector3(CurbWidth, CurbHeight, 1.05f);
                tas.GetComponent<MeshRenderer>().sharedMaterial = (i % 2 == 0) ? matBordurBeyaz : matBordurSiyah;
            }
        }

        private static void DisCevreBordurleriInsaEt(GameObject bordurParent)
        {
            GameObject disGrup = YeniAltGrup(bordurParent, "Dis_Cevre_Bordurleri");
            float sinir = 43.0f;
            float y = CurbHeight * 0.5f;

            BordurHattiCiz(disGrup, new Vector3(-sinir, y, -sinir), new Vector3(sinir, y, -sinir));
            BordurHattiCiz(disGrup, new Vector3(sinir, y, -sinir), new Vector3(sinir, y, sinir));
            BordurHattiCiz(disGrup, new Vector3(sinir, y, sinir), new Vector3(-sinir, y, sinir));
            BordurHattiCiz(disGrup, new Vector3(-sinir, y, sinir), new Vector3(-sinir, y, -sinir));
        }

        private static void BordurHattiCiz(GameObject parent, Vector3 baslangic, Vector3 bitis)
        {
            float mesafe = Vector3.Distance(baslangic, bitis);
            int adet = Mathf.Max(1, Mathf.RoundToInt(mesafe / CurbLength));
            Vector3 yon = (bitis - baslangic).normalized;
            if (yon == Vector3.zero) return;
            Quaternion rot = Quaternion.LookRotation(yon);
            float gercekUzunluk = mesafe / adet;

            for (int i = 0; i < adet; i++)
            {
                Vector3 pos = baslangic + yon * (gercekUzunluk * (i + 0.5f));
                GameObject tas = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tas.name = $"Bordur_{i}";
                tas.transform.SetParent(parent.transform);
                tas.transform.position = pos;
                tas.transform.rotation = rot;
                tas.transform.localScale = new Vector3(CurbWidth, CurbHeight, gercekUzunluk * 0.96f);
                tas.GetComponent<MeshRenderer>().sharedMaterial = (i % 2 == 0) ? matBordurBeyaz : matBordurSiyah;
            }
        }

        private static void SeritleriInsaEt(GameObject seritParent)
        {
            // Görseldeki kesikli beyaz orta şeritler
            // 1. Sol Ana Cadde (X = -12, güneyden döner kavşağa kadar)
            KesikliSeritHattiCiz(seritParent, new Vector3(-12f, 0.01f, -38f), new Vector3(-12f, 0.01f, 13f));

            // 2. Sağ Ana Cadde (X = 14, güneyden kuzeye tüm hat boyunca - tünel içi dahil)
            KesikliSeritHattiCiz(seritParent, new Vector3(14f, 0.01f, -38f), new Vector3(14f, 0.01f, 38f));

            // 3. Alt Yatay Ana Cadde (Z = -14, soldan sağa)
            KesikliSeritHattiCiz(seritParent, new Vector3(-38f, 0.01f, -14f), new Vector3(38f, 0.01f, -14f));

            // 4. Orta Yatay Cadde (Z = 16, döner kavşaktan sağa)
            KesikliSeritHattiCiz(seritParent, new Vector3(-3f, 0.01f, 16f), new Vector3(38f, 0.01f, 16f));
        }

        private static void KesikliSeritHattiCiz(GameObject parent, Vector3 baslangic, Vector3 bitis)
        {
            float mesafe = Vector3.Distance(baslangic, bitis);
            float adim = 3.2f;
            int adet = Mathf.FloorToInt(mesafe / adim);
            Vector3 yon = (bitis - baslangic).normalized;
            Quaternion rot = Quaternion.LookRotation(yon);

            for (int i = 0; i < adet; i++)
            {
                Vector3 pos = baslangic + yon * (i * adim + 1.2f);

                // Kavşak göbeklerinde şerit çizgisini kes
                bool kavsakIci =
                    (Mathf.Abs(pos.x - (-12f)) < 3.6f && Mathf.Abs(pos.z - (-14f)) < 3.6f) ||
                    (Mathf.Abs(pos.x - 14f) < 3.6f && Mathf.Abs(pos.z - (-14f)) < 3.6f) ||
                    (Mathf.Abs(pos.x - 14f) < 3.6f && Mathf.Abs(pos.z - 16f) < 3.6f);

                if (kavsakIci) continue;

                GameObject serit = GameObject.CreatePrimitive(PrimitiveType.Cube);
                serit.name = "Kesikli_Serit";
                serit.transform.SetParent(parent.transform);
                serit.transform.position = pos;
                serit.transform.rotation = rot;
                serit.transform.localScale = new Vector3(0.22f, 0.015f, 1.6f);
                serit.GetComponent<MeshRenderer>().sharedMaterial = matSeritBeyaz;
                Object.DestroyImmediate(serit.GetComponent<BoxCollider>());
            }
        }

        private static void YarimSilindirTunelInsaEt(GameObject parent, Vector3 merkez, float yaricap, float uzunluk)
        {
            // Görseldeki sağ orta yol üzerindeki yarım silindir tünel yapısı
            GameObject tunelRoot = new GameObject("Yarim_Silindir_Tunel_Gövde");
            tunelRoot.transform.SetParent(parent.transform);
            tunelRoot.transform.position = merkez;

            int segment = 24;
            float aciAdimi = 180f / segment;
            float parcaGenislik = (Mathf.PI * yaricap / segment) * 1.08f;

            for (int i = 0; i <= segment; i++)
            {
                float aciDeg = i * aciAdimi;
                float aciRad = aciDeg * Mathf.Deg2Rad;

                Vector3 lokalPos = new Vector3(Mathf.Cos(aciRad) * yaricap, Mathf.Sin(aciRad) * yaricap, 0f);
                GameObject kemerParca = GameObject.CreatePrimitive(PrimitiveType.Cube);
                kemerParca.name = $"Tunel_Segment_{i}";
                kemerParca.transform.SetParent(tunelRoot.transform);
                kemerParca.transform.localPosition = lokalPos;
                kemerParca.transform.localRotation = Quaternion.Euler(0f, 0f, aciDeg - 90f);
                kemerParca.transform.localScale = new Vector3(parcaGenislik, 0.35f, uzunluk);
                kemerParca.GetComponent<MeshRenderer>().sharedMaterial = matTunelKemer;
            }

            // Tünel içi tavan aydınlatması
            for (int i = -1; i <= 1; i++)
            {
                GameObject isikObj = new GameObject($"Tunel_Ic_Isik_{i + 2}");
                isikObj.transform.SetParent(tunelRoot.transform);
                isikObj.transform.localPosition = new Vector3(0f, yaricap - 0.5f, i * (uzunluk * 0.3f));

                Light light = isikObj.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1.0f, 0.85f, 1.0f);
                light.range = 12f;
                light.intensity = 1.5f;
            }
        }

        private static void TabelalariYerlestir(GameObject tabelalarGrup)
        {
            // Görseldeki konumlara birebir yerleştirilmiş tabelalar ve park bariyeri
            // 1. Sol Alt Ada Köşesindeki Yuvarlak Tabela
            TabelaInsaEt("Tabela_Sol_Alt_Hiz30", tabelalarGrup, new Vector3(-16.5f, 0f, -18.5f), 0f, matTabelaHiz30, SignShape.Circle);

            // 2. Sol Orta Ada Park Cebi Girişindeki Tabela ve Bariyer
            TabelaInsaEt("Tabela_Park_Cebi", tabelalarGrup, new Vector3(-16.5f, 0f, -6.5f), 0f, matTabelaMecburiYon, SignShape.Square);

            GameObject parkBariyer = GameObject.CreatePrimitive(PrimitiveType.Cube);
            parkBariyer.name = "Park_Alani_Bariyeri";
            parkBariyer.transform.SetParent(tabelalarGrup.transform);
            parkBariyer.transform.position = new Vector3(-16.8f, 0.35f, -5.0f);
            parkBariyer.transform.localScale = new Vector3(1.8f, 0.45f, 0.25f);
            parkBariyer.GetComponent<MeshRenderer>().sharedMaterial = matBordurBeyaz;

            // 3. Orta Ada Sol Köşesindeki Kavşak Tabelası
            TabelaInsaEt("Tabela_Kavsak_DUR", tabelalarGrup, new Vector3(-8.5f, 0f, -9.5f), 0f, matTabelaDur, SignShape.Octagon);

            // 4. Döner Kavşak Yaklaşım Tabelası
            TabelaInsaEt("Tabela_Doner_Kavsak", tabelalarGrup, new Vector3(-16.5f, 0f, 12.5f), 0f, matTabelaDonerKavsak, SignShape.Circle);

            // 5. Tünel Giriş Uyarı Tabelası
            TabelaInsaEt("Tabela_Tunel_Uyari", tabelalarGrup, new Vector3(18.5f, 0f, -7.5f), 0f, matTabelaTunel, SignShape.Triangle);
        }

        private enum SignShape { Circle, Octagon, Triangle, Square }

        private static void TabelaInsaEt(string isim, GameObject parent, Vector3 pos, float yRotation, Material signFaceMat, SignShape shape)
        {
            GameObject tabelaRoot = new GameObject(isim);
            tabelaRoot.transform.SetParent(parent.transform);
            tabelaRoot.transform.position = pos;
            tabelaRoot.transform.rotation = Quaternion.Euler(0f, yRotation, 0f);

            float direkBoyu = 2.2f;
            float direkCap = 0.08f;
            float tabelaEbat = 0.85f;

            GameObject direk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            direk.name = "Direk";
            direk.transform.SetParent(tabelaRoot.transform);
            direk.transform.localPosition = new Vector3(0f, direkBoyu * 0.5f, 0f);
            direk.transform.localScale = new Vector3(direkCap, direkBoyu * 0.5f, direkCap);
            direk.GetComponent<MeshRenderer>().sharedMaterial = matMetalDirek;

            Vector3 levhaMerkez = new Vector3(0f, direkBoyu + tabelaEbat * 0.35f, 0f);

            GameObject levhaArka;
            if (shape == SignShape.Circle || shape == SignShape.Octagon)
            {
                levhaArka = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                levhaArka.transform.localPosition = levhaMerkez;
                levhaArka.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                levhaArka.transform.localScale = new Vector3(tabelaEbat, 0.02f, tabelaEbat);
            }
            else
            {
                levhaArka = GameObject.CreatePrimitive(PrimitiveType.Cube);
                levhaArka.transform.localPosition = levhaMerkez;
                levhaArka.transform.localRotation = Quaternion.identity;
                levhaArka.transform.localScale = new Vector3(tabelaEbat, tabelaEbat, 0.03f);
            }

            levhaArka.name = "Levha_Govde";
            levhaArka.transform.SetParent(tabelaRoot.transform);
            levhaArka.GetComponent<MeshRenderer>().sharedMaterial = matTabelaArka;

            GameObject onYuz = GameObject.CreatePrimitive(PrimitiveType.Quad);
            onYuz.name = "Tabela_Yuzu";
            onYuz.transform.SetParent(tabelaRoot.transform);
            onYuz.transform.localPosition = levhaMerkez + new Vector3(0f, 0f, -0.025f);
            onYuz.transform.localScale = new Vector3(tabelaEbat * 0.95f, tabelaEbat * 0.95f, 1f);
            onYuz.GetComponent<MeshRenderer>().sharedMaterial = signFaceMat;
            Object.DestroyImmediate(onYuz.GetComponent<MeshCollider>());
        }

        #endregion

        #region Dairesel Mesh ve Prosedürel Tabela Dokuları

        private static Mesh OlusturDaireMesh(float yaricap, int segmentler)
        {
            Mesh mesh = new Mesh();
            Vector3[] vertices = new Vector3[segmentler + 1];
            Vector2[] uv = new Vector2[segmentler + 1];
            int[] triangles = new int[segmentler * 3];

            vertices[0] = Vector3.zero;
            uv[0] = new Vector2(0.5f, 0.5f);
            float adimAci = Mathf.PI * 2f / segmentler;

            for (int i = 0; i < segmentler; i++)
            {
                float aci = i * adimAci;
                float x = Mathf.Cos(aci) * yaricap;
                float z = Mathf.Sin(aci) * yaricap;
                vertices[i + 1] = new Vector3(x, 0f, z);
                uv[i + 1] = new Vector2(x / (yaricap * 2f) + 0.5f, z / (yaricap * 2f) + 0.5f);

                int sonraki = (i + 1) % segmentler + 1;
                triangles[i * 3 + 0] = 0;
                triangles[i * 3 + 1] = sonraki;
                triangles[i * 3 + 2] = i + 1;
            }

            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static GameObject YeniAltGrup(GameObject parent, string isim)
        {
            GameObject grup = new GameObject(isim);
            grup.transform.SetParent(parent.transform);
            grup.transform.localPosition = Vector3.zero;
            grup.transform.localRotation = Quaternion.identity;
            return grup;
        }

        private static Texture2D CreateDurTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color red = new Color(0.85f, 0.10f, 0.10f, 1f);
            Color white = Color.white;
            Color clear = new Color(0, 0, 0, 0);

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, clear);

            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float radius = size * 0.46f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float d = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y), (Mathf.Abs(p.x) + Mathf.Abs(p.y)) * 0.7071f);
                    if (d <= radius)
                        tex.SetPixel(x, y, d >= radius - 8f ? white : red);
                }
            }

            DrawLetterD(tex, 60, 95, 36, 66, white);
            DrawLetterU(tex, 110, 95, 36, 66, white);
            DrawLetterR(tex, 160, 95, 36, 66, white);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateDonerKavsakTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color blue = new Color(0.08f, 0.35f, 0.82f, 1f);
            Color white = Color.white;
            Color clear = new Color(0, 0, 0, 0);

            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float radius = size * 0.46f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center);
                    tex.SetPixel(x, y, d <= radius ? (d >= radius - 7f ? white : blue) : clear);
                }
            }

            float ringRadius = 55f;
            float ringThickness = 10f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center);
                    if (Mathf.Abs(d - ringRadius) <= ringThickness * 0.5f)
                    {
                        float angle = Mathf.Atan2(y - center.y, x - center.x) * Mathf.Rad2Deg;
                        if (angle < 0) angle += 360f;
                        if ((angle > 20 && angle < 100) || (angle > 140 && angle < 220) || (angle > 260 && angle < 340))
                            tex.SetPixel(x, y, white);
                    }
                }
            }

            DrawArrowHead(tex, new Vector2(center.x + 55f, center.y + 10f), new Vector2(0, 1), white);
            DrawArrowHead(tex, new Vector2(center.x - 45f, center.y + 35f), new Vector2(-1, -0.5f), white);
            DrawArrowHead(tex, new Vector2(center.x - 10f, center.y - 55f), new Vector2(1, -0.5f), white);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateHizLimitTexture(int speed)
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color red = new Color(0.85f, 0.12f, 0.12f, 1f);
            Color white = Color.white;
            Color black = new Color(0.1f, 0.1f, 0.12f, 1f);
            Color clear = new Color(0, 0, 0, 0);

            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float radius = size * 0.46f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center);
                    tex.SetPixel(x, y, d <= radius ? (d >= radius - 22f ? red : white) : clear);
                }
            }

            DrawDigit3(tex, 75, 90, 44, 76, black);
            DrawDigit0(tex, 135, 90, 44, 76, black);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateTunelTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color red = new Color(0.85f, 0.12f, 0.12f, 1f);
            Color white = Color.white;
            Color dark = new Color(0.15f, 0.15f, 0.18f, 1f);
            Color clear = new Color(0, 0, 0, 0);

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, clear);

            Vector2 p1 = new Vector2(128, 235);
            Vector2 p2 = new Vector2(20, 30);
            Vector2 p3 = new Vector2(236, 30);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y);
                    if (PointInTriangle(p, p1, p2, p3))
                    {
                        float minD = Mathf.Min(DistanceToLine(p, p1, p2), DistanceToLine(p, p2, p3), DistanceToLine(p, p3, p1));
                        tex.SetPixel(x, y, minD < 14f ? red : white);
                    }
                }
            }

            for (int y = 60; y < 135; y++)
            {
                for (int x = 90; x <= 166; x++)
                {
                    if (y <= 100 || Vector2.Distance(new Vector2(x, y), new Vector2(128, 100)) <= 38f)
                        tex.SetPixel(x, y, dark);
                }
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D CreateMecburiYonTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color blue = new Color(0.08f, 0.35f, 0.82f, 1f);
            Color white = Color.white;

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, (x < 10 || x > 245 || y < 10 || y > 245) ? white : blue);

            FillRect(tex, 118, 65, 20, 85, white);
            DrawArrowHead(tex, new Vector2(128, 150), new Vector2(0, 1), white, 35f);
            tex.Apply();
            return tex;
        }

        private static void FillRect(Texture2D tex, int rx, int ry, int w, int h, Color col)
        {
            for (int y = ry; y < ry + h; y++)
                for (int x = rx; x < rx + w; x++)
                    if (x >= 0 && x < tex.width && y >= 0 && y < tex.height)
                        tex.SetPixel(x, y, col);
        }

        private static void DrawArrowHead(Texture2D tex, Vector2 tip, Vector2 dir, Color col, float size = 20f)
        {
            dir = dir.normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            Vector2 left = tip - dir * size + perp * (size * 0.7f);
            Vector2 right = tip - dir * size - perp * (size * 0.7f);

            int minX = Mathf.FloorToInt(Mathf.Min(tip.x, left.x, right.x));
            int maxX = Mathf.CeilToInt(Mathf.Max(tip.x, left.x, right.x));
            int minY = Mathf.FloorToInt(Mathf.Min(tip.y, left.y, right.y));
            int maxY = Mathf.CeilToInt(Mathf.Max(tip.y, left.y, right.y));

            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                    if (PointInTriangle(new Vector2(x, y), tip, left, right))
                        tex.SetPixel(x, y, col);
        }

        private static void DrawLetterD(Texture2D tex, int x, int y, int w, int h, Color col)
        {
            int t = 9;
            FillRect(tex, x, y, t, h, col);
            FillRect(tex, x, y + h - t, w - t, t, col);
            FillRect(tex, x, y, w - t, t, col);
            FillRect(tex, x + w - t, y + t, t, h - 2 * t, col);
        }

        private static void DrawLetterU(Texture2D tex, int x, int y, int w, int h, Color col)
        {
            int t = 9;
            FillRect(tex, x, y, t, h, col);
            FillRect(tex, x + w - t, y, t, h, col);
            FillRect(tex, x, y, w, t, col);
        }

        private static void DrawLetterR(Texture2D tex, int x, int y, int w, int h, Color col)
        {
            int t = 9;
            int midY = y + h / 2;
            FillRect(tex, x, y, t, h, col);
            FillRect(tex, x, y + h - t, w, t, col);
            FillRect(tex, x + w - t, midY, t, h / 2, col);
            FillRect(tex, x, midY, w, t, col);
            FillRect(tex, x + w - t, y, t, midY - y, col);
        }

        private static void DrawDigit3(Texture2D tex, int x, int y, int w, int h, Color col)
        {
            int t = 9;
            int midY = y + h / 2;
            FillRect(tex, x, y + h - t, w, t, col);
            FillRect(tex, x, midY - t / 2, w, t, col);
            FillRect(tex, x, y, w, t, col);
            FillRect(tex, x + w - t, y, t, h, col);
        }

        private static void DrawDigit0(Texture2D tex, int x, int y, int w, int h, Color col)
        {
            int t = 9;
            FillRect(tex, x, y, t, h, col);
            FillRect(tex, x + w - t, y, t, h, col);
            FillRect(tex, x, y + h - t, w, t, col);
            FillRect(tex, x, y, w, t, col);
        }

        private static bool PointInTriangle(Vector2 pt, Vector2 v1, Vector2 v2, Vector2 v3)
        {
            float d1 = Sign(pt, v1, v2);
            float d2 = Sign(pt, v2, v3);
            float d3 = Sign(pt, v3, v1);
            bool hasNeg = (d1 < 0) || (d2 < 0) || (d3 < 0);
            bool hasPos = (d1 > 0) || (d2 > 0) || (d3 > 0);
            return !(hasNeg && hasPos);
        }

        private static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
        {
            return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
        }

        private static float DistanceToLine(Vector2 point, Vector2 lineStart, Vector2 lineEnd)
        {
            float l2 = (lineEnd - lineStart).sqrMagnitude;
            if (l2 == 0) return Vector2.Distance(point, lineStart);
            float t = Mathf.Clamp01(Vector2.Dot(point - lineStart, lineEnd - lineStart) / l2);
            Vector2 proj = lineStart + t * (lineEnd - lineStart);
            return Vector2.Distance(point, proj);
        }

        #endregion
    }
}