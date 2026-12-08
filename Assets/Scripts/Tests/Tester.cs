using UnityEngine;
using VContainer;

public class Tester : MonoBehaviour {
    private ITestExcute _testExcute = default;
    private PlayerInputReader _inputReader = default;

    [Inject]
    public void Construct(ITestExcute testExcute, PlayerInputReader inputReader) {
        _testExcute = testExcute;
        _inputReader = inputReader;
    }

    private void Update() {
        if(_inputReader.MoveInput != Vector2.zero) {
            _testExcute.ExcuteTest();
        }
    }

    public void Test() {
        _testExcute.ExcuteTest();
    }
}