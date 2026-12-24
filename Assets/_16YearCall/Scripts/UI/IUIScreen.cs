using UnityEngine;

public interface IUIScreen
{
    GameObject RootObject { get; }
    GameObject FirstSelected { get; } // Nút được focus sẵn cho phím mũi tên / Enter
    void OnOpen();
    void OnClose();
    void RequestClose(); // Được gọi khi nhấn Esc ở lớp trên cùng
}