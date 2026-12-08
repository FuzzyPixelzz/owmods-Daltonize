using System.Linq;

using UnityEngine;
using UnityEngine.SceneManagement;
using OWML.Common;
using OWML.ModHelper;

namespace Daltonize;
public class Daltonize : ModBehaviour
{
	internal class DaltonPost : MonoBehaviour
	{
		private void OnRenderImage(RenderTexture src, RenderTexture dst)
		{
			Material mat = Daltonize.DaltonMat;
			if (mat && _Mode != 0) {
				Graphics.Blit(src, dst, mat);
			} else {
				Graphics.Blit(src, dst);
			}
		}
	}
	
	public static Material DaltonMat {get; private set;}
	private static readonly int
	_Mode = Shader.PropertyToID("_Mode"),
	_Str  = Shader.PropertyToID("_Str"),
	_Sev  = Shader.PropertyToID("_Sev"),
	_Sim  = Shader.PropertyToID("_Sim");

	private void
	AttachToAll()
	{
		foreach (Camera cam in Camera.allCameras)
			if (cam.CompareTag("MainCamera") && !cam.GetComponent<DaltonPost>())
				cam.gameObject.AddComponent<DaltonPost>();
	}

	public override void
	Configure(IModConfig cfg)
	{
		string mS; int mI;
		float str, sev;
		bool sim;
		
		if (!DaltonMat)
			return;
		mS = cfg.GetSettingsValue<string>("Mode");
		mI = mS switch {"Protanopia"      => 1,
			            "Tritanopia"      => 3,
			           "Deuteranopia"     => 2,
			           "Achromatopsia"    => 4,
			                  _           => 0};

		str = cfg.GetSettingsValue<float>("Strength");
		sev = cfg.GetSettingsValue<float>("Severity");
		sim = cfg.GetSettingsValue<bool>("Simulate CVD");

		DaltonMat.SetInt(_Mode, mI);
		DaltonMat.SetFloat(_Str, str);
		DaltonMat.SetFloat(_Sev, sev);
		DaltonMat.SetInt(_Sim, sim ? 1 : 0);
	}

	private bool
	LoadBundle()
	{
		AssetBundle blb;
		Material mat;
		Shader s;
		
		blb = ModHelper.Assets.LoadBundle("dalton");
		if (!blb)
			return false;

		mat = blb.LoadAllAssets<Material>().FirstOrDefault();
		if (mat)
			DaltonMat = new Material(mat);
		else {
			s = blb.LoadAllAssets<Shader>().FirstOrDefault(_s => _s.name == "Hidden/daltonize") ?? blb.LoadAllAssets<Shader>().FirstOrDefault();
			if (!s) {
				blb.Unload(false);
				return false;
			}
			DaltonMat = new Material(s);
		}

		DaltonMat.hideFlags = HideFlags.HideAndDontSave;
		blb.Unload(false);
		return true;
	}

	private void
	OnDestroy()
	{
		SceneManager.sceneLoaded -= OnScene;
		if (DaltonMat)
			Destroy(DaltonMat);
	}

	private void
	OnScene(Scene _, LoadSceneMode __)
	{
		AttachToAll();
	}

	private void
	Update()
	{
		if (DaltonMat && Camera.main && !Camera.main.GetComponent<DaltonPost>())
			Camera.main.gameObject.AddComponent<DaltonPost>();
	}

	private void
	Start()
	{
		if (!LoadBundle()) {
			ModHelper.Console.WriteLine("Failed to load the required AssetBundle! Stop.", MessageType.Error);
			return;
		}
		Configure(ModHelper.Config);
		
		SceneManager.sceneLoaded += OnScene;
		AttachToAll();
		ModHelper.Console.WriteLine("Daltonize 0.1.0 loaded successfully!", MessageType.Success);
	}
}
