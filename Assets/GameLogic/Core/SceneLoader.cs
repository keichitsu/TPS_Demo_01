// Desc: 场景加载器
// Func : 封装场景加载。单机/无网络时使用 Unity SceneManager；联网后使用 NGO SceneManager 保证网络场景同步
// Time: 2026-05-04

using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneLoader
{
    /// <summary>同步加载场景（仅用于网络未启动前的场景跳转，如 AppMain→MainMenu）</summary>
    public static void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    public static AsyncOperation LoadSceneAsync(string sceneName)
    {
        return SceneManager.LoadSceneAsync(sceneName);
    }

    /// <summary>通过 NGO 加载场景（联网后必须使用此方法，保证所有客户端场景同步）</summary>
    public static void LoadSceneNetwork(string sceneName)
    {
        NetworkManager.Singleton.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
    }
}
