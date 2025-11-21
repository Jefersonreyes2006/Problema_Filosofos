using System;
using System.Threading;
using System.Collections.Generic;

namespace FilosofosComiendo
{
    class Palillo
    {
        public int Id { get; private set; }
        // Representacion del estado para cada palillo
        private int estado = 0; // Estado: 0 = disponible, 1 = no disponible
        private readonly object lockObj = new object();

        // Por defecto el estado del palillo sera disponible
        public Palillo(int id)
        {
            Id = id;
            estado = 0;
        }

        // Marca como tomado (no disponible)
        // Esta funcion sera llamada en caso de que el palillo este disponible
        public void Tomar()
        {
            lock (lockObj)
            {
                estado = 1;
            }
        }

        // Libera el palillo (disponible)
        // Se ejecutara cada que el filosofo de un bocado
        public void Liberar()
        {
            lock (lockObj)
            {
                estado = 0;
            }
        }

        // Devuelve el estado actual (0 o 1)
        // Es el getter, se usara en condiciones donde se desea saber si esta disponible (0)
        public int Estado()
        {
            lock (lockObj)
            {
                return estado;
            }
        }

        // Exponer el objeto de bloqueo para locking externo ordenado
        public object LockObj => lockObj;
    }

    // En nuestro caso, cada filosofo sera un hilo con un rango de [2, 10]
    class Filosofo
    {
        public int Numero { get; private set; }
        public string Nombre { get; private set; }
        public int Bocados { get; private set; }

        private Palillo palilloIzq;
        private Palillo palilloDer;
        private SemaphoreSlim semaforo; // para evitar interbloqueo, inanicion
        private static readonly object consoleLock = new object(); // para sincronizar salidas a consola
        private Thread hilo;


        public Filosofo(int numero, string nombre, int comida, Palillo izq, Palillo der, SemaphoreSlim semaforoGlobal)
        {
            Numero = numero;
            Nombre = nombre;
            Bocados = comida;
            palilloIzq = izq;
            palilloDer = der;
            semaforo = semaforoGlobal;
            hilo = new Thread(Comer) { Name = $"Filosofo-{Numero}" }; // Comer es el parametro que inicializa la accion del filosofo {Esta pensando}
        }

        // Inicia el hilo
        public void Start() => hilo.Start();

        // Espera a que termine el hilo
        public void Join() => hilo.Join();

        // Método ejecutado por el hilo
        private void Comer()
        {
            Imprimir($"{Nombre} está pensando."); // Cada filosofo inicia con esa accion

            while (Bocados > 0) // Siempre y cuando haya comida se ejecutara el bloque
            {
                // Pide permiso al semaforo
                semaforo.Wait();

                try
                {
                    // Lock ordenado por Id
                    Palillo primero = palilloIzq.Id < palilloDer.Id ? palilloIzq : palilloDer;
                    Palillo segundo = palilloIzq.Id < palilloDer.Id ? palilloDer : palilloIzq;

                    lock (primero.LockObj)
                    {
                        lock (segundo.LockObj)
                        {
                            // Verifica si están disponibles
                            if (palilloIzq.Estado() == 0 && palilloDer.Estado() == 0)
                            {
                                palilloIzq.Tomar();
                                palilloDer.Tomar();
                                Imprimir($"{Nombre} ha tomado los palillos {palilloDer.Id}, {palilloIzq.Id} y va a comer un bocado.");

                                // El semaforo y el bloque de codigo solo permitira un bocado por filosofo
                                Bocados--;
                                Imprimir($"{Nombre} comió un bocado. Comida restante: {Bocados}.");
                                Thread.Sleep(1);

                                // Libera palillos inmediatamente
                                palilloIzq.Liberar();
                                palilloDer.Liberar();
                                Imprimir($"{Nombre} liberó sus palillos.");
                            }
                            else
                            {
                                Imprimir($"{Nombre} no puede comer porque algún palillo está ocupado.");
                            }
                        }
                    }
                }
                finally
                {
                    semaforo.Release();
                }

                // Si queda comida, vuelve a pensar antes de intentar otro bocado.
                if (Bocados > 0)
                {
                    Imprimir($"{Nombre} sigue pensando mientras espera su turno.");
                    Thread.Sleep(5);
                }
            }

            Imprimir($"{Nombre} terminó su plato y se retira.");
        }

        // Método para imprimir en consola con el número del filósofo
        private void Imprimir(string mensaje)
        {
            lock (consoleLock)
            {
                Console.WriteLine($"{mensaje}");
            }
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Problema de los Filósofos");
            int n;
            while (true)
            {
                Console.Write("Introduce el número de filósofos (2 a 10): ");
                string entrada = Console.ReadLine();

                if (!int.TryParse(entrada, out n))
                {
                    Console.WriteLine("Error: introduce un número entero.");
                    continue;
                }
                if (n < 2 || n > 10)
                {
                    Console.WriteLine("Error: el número debe ser >= 2 y <= 10.");
                    continue;
                }
                break;
            }

            // Inicializar palillos
            Palillo[] palillos = new Palillo[n];
            for (int i = 0; i < n; i++)
                palillos[i] = new Palillo(i);

            // Semaforo con capacidad n-1 para evitar interbloqueo
            SemaphoreSlim semaforo = new SemaphoreSlim(n - 1, n - 1);

            // Crear filósofos
            List<Filosofo> filosofos = new List<Filosofo>();
            Random rnd = new Random();

            for (int i = 0; i < n; i++)
            {
                int bocados = rnd.Next(1, 11); // 1 a 10
                string nombre = $"Filosofo-{i + 1}";
                Palillo izq = palillos[i];
                Palillo der = palillos[(i + 1) % n];
                var filosofo = new Filosofo(i + 1, nombre, bocados, izq, der, semaforo);
                filosofos.Add(filosofo);
            }

            Console.WriteLine("Filósofos y palillos en escena. Iniciando hilos...");

            // Iniciar hilos
            foreach (var f in filosofos) f.Start();

            // Esperar que todos terminen
            foreach (var f in filosofos) f.Join();

            Console.WriteLine("Todos los filósofos han terminado de comer.");
            Console.WriteLine("Pulsa Enter para salir...");
            Console.ReadLine();
        }
    }
}