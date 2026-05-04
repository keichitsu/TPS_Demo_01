// Desc: 场景加载器
// Func: 提供同步和异步两种场景加载方式，封装 UnityEngine.SceneManagement 调用
// Time: 2026-05-04

using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneLoader
{
    public static void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    public static AsyncOperation LoadSceneAsync(string sceneName)
    {
        return SceneManager.LoadSceneAsync(sceneName);
    }
}
