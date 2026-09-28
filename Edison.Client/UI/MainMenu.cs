using Edison.Client.Network;
using Edison.Client.Services;
using Edison.Client.Session;
using Edison.Common.Protocol;

namespace Edison.Client.UI;

public class MainMenu
{
    private readonly AuthMenu _authMenu;
    private readonly VehicleMenu _vehicleMenu;
    private readonly ReservationMenu _reservationMenu;
    private readonly HistoryMenu _historyMenu;

    public MainMenu(TcpClient client)
    {
        _authMenu = new AuthMenu(new AuthClientService(client));
        _vehicleMenu = new VehicleMenu(new VehicleClientService(client));
        _reservationMenu = new ReservationMenu(new ReservationClientService(client));
        _historyMenu = new HistoryMenu(new HistoryClientService(client));
    }

    private static void Pause()
    {
        Console.Write("\nPresione Enter para volver al menú...");
        Console.ReadLine();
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

                    case "1":  _vehicleMenu.ShowAdd(); Pause(); break;
                    case "2":  _vehicleMenu.ShowUpdate(); Pause(); break;
                    case "3":  _vehicleMenu.ShowDelete(); Pause(); break;
                    case "4":  _vehicleMenu.ShowSearch(); Pause(); break;
                    case "5":  _vehicleMenu.ShowDetail(); Pause(); break;
                    case "6":  _reservationMenu.ShowRequestReservation(); Pause(); break;
                    case "7":  _reservationMenu.ShowCancelReservation(); Pause(); break;
                    case "8":  _reservationMenu.ShowReservations(); Pause(); break;
                    case "9":  _historyMenu.ShowHistory(); Pause(); break;
                    case "10": _authMenu.ShowLogout(); Pause(); break;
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
                    case "1":_authMenu.ShowRegister(); Pause(); break;
                    case "2":_authMenu.ShowLogin(); Pause(); break;
                    case "0":return;
                    default:Console.WriteLine("Opción inválida."); break;
                }
            }
        }
    }
}
