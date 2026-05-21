// Desc: 游戏启动引导脚本
// Func : 挂载到 AppMain 场景根对象上，初始化全局服务并跳转到主菜单
// Note : AppMain→MainMenu 在网络未启动前执行，使用 Unity SceneManager 即可；MainMenu→GameLevel 必须使用 SceneLoader.LoadSceneNetwork()
// Time: 2026-05-04

using UnityEngine;
using UnityEngine.SceneManagement;

public class AppMain : MonoBehaviour
{
    [SerializeField] private string _mainMenuScene = "MainMenu";

    private void Start()
    {
        // 初始化全局服务
        DontDestroyOnLoad(gameObject);

        // 加载主菜单（此时网络尚未启动，使用普通场景加载）
        SceneManager.LoadScene(_mainMenuScene);
    }
}