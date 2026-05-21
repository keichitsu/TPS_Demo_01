// Desc: 武器后坐力控制
// Func : 模拟射击时的枪口上跳和水平偏移，每帧向原始位置恢复。
//        挂载在武器预制体上，由 WeaponBase 在开火时触发。
// Time: 2026-05-21

using UnityEngine;

public class WeaponRecoil : MonoBehaviour
{
    [SerializeField] private WeaponData _data;

    private Vector3 _currentRecoil;
    private Vector3 _targetRecoil;

    public Vector3 RecoilOffset => _currentRecoil;

    /// <summary>由 WeaponBase 在开火时调用</summary>
    public void ApplyRecoil()
    {
        if (_data == null) return;

        float vertical = Random.Range(_data.RecoilVertical * 0.7f, _data.RecoilVertical);
        float horizontal = Random.Range(-_data.RecoilHorizontal, _data.RecoilHorizontal);

        _targetRecoil += new Vector3(-vertical, horizontal, 0);
    }

    private void Update()
    {
        // 平滑恢复到零
        _currentRecoil = Vector3.Lerp(
            _currentRecoil,
            _targetRecoil,
            _data != null ? _data.RecoilRecoverySpeed * Time.deltaTime : 10f * Time.deltaTime
        );

        // 缓慢自动恢复 target
        _targetRecoil = Vector3.Lerp(_targetRecoil, Vector3.zero, 3f * Time.deltaTime);
    }

    private void OnEnable()
    {
        _currentRecoil = Vector3.zero;
        _targetRecoil = Vector3.zero;
    }
}
