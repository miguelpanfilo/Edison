using Edison.Client.Network;
using Edison.Client.Services;
using Edison.Client.Session;

namespace Edison.Client.UI;

public class MainMenu
{
    private readonly AuthMenu _authMenu;
    private readonly VehiculoMenu _vehiculoMenu;

    public MainMenu(ClienteTcp client)
    {
        _authMenu = new AuthMenu(client);
        _vehiculoMenu = new VehiculoMenu(new VehiculoClientService(client));
    }

    public void Show()
    {
        while (true)
        {
            Console.WriteLine("\n*** EDISON ***");

            if (CurrentSession.IsLoggedIn)
            {
                Console.WriteLine($"[Sesión activa: {CurrentSession.Username}]");
                Console.WriteLine("--- Vehículos ---");
                Console.WriteLine("1. Dar de alta un modelo");
                Console.WriteLine("2. Modificar un modelo");
                Console.WriteLine("3. Dar de baja un modelo");
                Console.WriteLine("4. Buscar vehículos");
                Console.WriteLine("5. Consultar vehículo");
                Console.WriteLine("--- Reservas ---");
                Console.WriteLine("6. Solicitar reserva");
                Console.WriteLine("7. Cancelar reserva");
                Console.WriteLine("8. Ver estado de reservas");
                Console.WriteLine("--- Cuenta ---");
                Console.WriteLine("9. Historial de actividades");
                Console.WriteLine("10. Cerrar sesión");
                Console.WriteLine("0. Salir");
                Console.Write("Opción: ");

                switch (Console.ReadLine())
                {
                    case "1":  _vehiculoMenu.ShowAlta(); break;
                    case "2":  _vehiculoMenu.ShowModificar(); break;
                    case "4":  _vehiculoMenu.ShowBuscar(); break;
                    case "3":
                    case "5":
                    case "6":
                    case "7":
                    case "8":
                    case "9":  Console.WriteLine("[Próximamente]"); break;
                    case "10": _authMenu.ShowLogout(); break;
                    case "0":  return;
                    default:   Console.WriteLine("Opción inválida."); break;
                }
            }
            else
            {
                Console.WriteLine("1. Registrarse");
                Console.WriteLine("2. Iniciar sesión");
                Console.WriteLine("0. Salir");
                Console.Write("Opción: ");

                switch (Console.ReadLine())
                {
                    case "1":_authMenu.ShowRegister(); break;
                    case "2":_authMenu.ShowLogin(); break;
                    case "0":return;
                    default:Console.WriteLine("Opción inválida."); break;
                }
            }
        }
    }
}
