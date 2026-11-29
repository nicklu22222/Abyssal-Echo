using System.Collections;
using AbyssalEcho.RoleB;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace AbyssalEcho.RoleC
{
    // Backend for the dedicated, gameplay-free menu scene. It owns only a black
    // camera and RoleC's UI; the hull and every gameplay system stay unloaded.
    public class MenuFlow : MonoBehaviour, IRoleCBackend
    {
        private readonly VoyageSnapshot menuSnapshot = new VoyageSnapshot();
        private readonly ShopBalance shopBalance = new ShopBalance();
        private bool loading;

        private void Awake()
        {
            GameObject cameraObject = new GameObject("Menu Camera");
            cameraObject.transform.SetParent(transform, false);
            Camera menuCamera = cameraObject.AddComponent<Camera>();
            menuCamera.clearFlags = CameraClearFlags.SolidColor;
            menuCamera.backgroundColor = Color.black;
            menuCamera.cullingMask = 0;
            menuCamera.depth = -1f;

            GameObject uiObject = new GameObject("RoleC Menu UI");
            uiObject.transform.SetParent(transform, false);
            uiObject.SetActive(false);
            RoleCUI ui = uiObject.AddComponent<RoleCUI>();
            ui.BackendComponent = this;
            uiObject.SetActive(true);
        }

        public VoyageSnapshot ReadSnapshot() { return menuSnapshot.Copy(); }
        public ShopBalance ReadShopBalance() { return shopBalance; }
        public bool HasSave() { return VoyageSave.Exists(); }
        public void NewGame(VoyageGameMode mode) { BeginLoad(mode, false); }
        public void LoadSave() { if (HasSave()) BeginLoad(VoyageGameMode.Story, true); }

        private void BeginLoad(VoyageGameMode mode, bool loadSave)
        {
            if (loading)
                return;
            loading = true;
            EventSystem menuEvents = FindFirstObjectByType<EventSystem>();
            if (menuEvents != null)
                Destroy(menuEvents.gameObject);
            AudioListener menuListener = FindFirstObjectByType<AudioListener>();
            if (menuListener != null)
                Destroy(menuListener);
            DontDestroyOnLoad(gameObject);
            StartCoroutine(LoadGame(mode, loadSave));
        }

        private IEnumerator LoadGame(VoyageGameMode mode, bool loadSave)
        {
            AsyncOperation operation = SceneManager.LoadSceneAsync("GameScene", LoadSceneMode.Single);
            if (operation == null)
            {
                loading = false;
                yield break;
            }
            yield return operation;
            RoleBGameController controller = FindFirstObjectByType<RoleBGameController>();
            if (controller != null)
            {
                if (loadSave)
                    controller.LoadSavedVoyage();
                else
                    controller.StartNewVoyage(mode);
            }
            else
            {
                Debug.LogError("GameScene has no RoleBGameController.");
            }
            Destroy(gameObject);
        }

        public void SetPaused(bool paused) { }
        public void SetUiInputBlocked(bool blocked) { }
        public bool TryBuy(SupplyItem item, out string message)
        {
            message = "Dock before buying supplies.";
            return false;
        }
        public void DepartStation() { }
        public void ReturnToMenu() { }
    }
}
