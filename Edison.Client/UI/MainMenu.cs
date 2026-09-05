namespace Edison.Client.UI;

public class MainMenu
{
    private readonly AuthMenu _authMenu = new();

    public void Show()
    {
        while (true)
        {
            Console.WriteLine("\n*** EDISON ***");
            Console.WriteLine("1. Registrarse");
            Console.WriteLine("2. Iniciar sesión");
            Console.WriteLine("0. Salir");
            Console.Write("Opción: ");

            switch (Console.ReadLine())
            {
                case "1": _authMenu.ShowRegister(); break;
                case "2": _authMenu.ShowLogin(); break;
                case "0": return;
                default: Console.WriteLine("Opción inválida."); break;
            }
        }
    }
}
