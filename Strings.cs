using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;

namespace EcoFlowWidget {
    static class L {
        static readonly string[] keys=("settings|show|refresh|exit|subtitle|keys|access|secret|serial|region|capacity|demo|note|save|cancel|caperr|keyerr|saveerr|already|urlerr|apierr|nodev|listfail|fields|offline|http|demotag|tocharge|toempty|watts|hour|minute|kilowatts").Split('|');
        static readonly Dictionary<string,string> extra = new Dictionary<string,string> {
            {"en|startup","Start with Windows"}, {"ru|startup","Запускать при входе в Windows"},
            {"uk|startup","Запускати під час входу у Windows"}, {"de|startup","Beim Anmelden bei Windows starten"},
            {"fr|startup","Démarrer à l’ouverture de session Windows"}, {"es|startup","Iniciar al iniciar sesión en Windows"},
            {"pl|startup","Uruchamiaj po zalogowaniu do Windows"}, {"it|startup","Avvia all’accesso a Windows"},
            {"pt|startup","Iniciar ao entrar no Windows"}, {"zh|startup","登录 Windows 时启动"},
            {"ja|startup","Windowsへのサインイン時に起動"}, {"ko|startup","Windows 로그인 시 시작"},
            {"en|interval","Refresh interval"}, {"ru|interval","Интервал обновления"},
            {"uk|interval","Інтервал оновлення"}, {"de|interval","Aktualisierungsintervall"},
            {"fr|interval","Intervalle d’actualisation"}, {"es|interval","Intervalo de actualización"},
            {"pl|interval","Częstotliwość odświeżania"}, {"it|interval","Intervallo di aggiornamento"},
            {"pt|interval","Intervalo de atualização"}, {"zh|interval","刷新间隔"},
            {"ja|interval","更新間隔"}, {"ko|interval","새로 고침 간격"},
            {"en|showinput","Also show input power while charging"}, {"ru|showinput","Также показывать входную мощность при зарядке"},
            {"uk|showinput","Також показувати вхідну потужність під час заряджання"}, {"de|showinput","Eingangsleistung beim Laden zusätzlich anzeigen"},
            {"fr|showinput","Afficher aussi la puissance d’entrée en charge"}, {"es|showinput","Mostrar también la potencia de entrada al cargar"},
            {"pl|showinput","Pokazuj też moc wejściową podczas ładowania"}, {"it|showinput","Mostra anche la potenza in ingresso durante la carica"},
            {"pt|showinput","Mostrar também a potência de entrada ao carregar"}, {"zh|showinput","充电时同时显示输入功率"},
            {"ja|showinput","充電中は入力電力も表示"}, {"ko|showinput","충전 중 입력 전력도 표시"},
            {"en|alltaskbars","Show on all taskbars"}, {"ru|alltaskbars","Показывать на всех панелях задач"},
            {"uk|alltaskbars","Показувати на всіх панелях завдань"}, {"de|alltaskbars","Auf allen Taskleisten anzeigen"},
            {"fr|alltaskbars","Afficher sur toutes les barres des tâches"}, {"es|alltaskbars","Mostrar en todas las barras de tareas"},
            {"pl|alltaskbars","Pokazuj na wszystkich paskach zadań"}, {"it|alltaskbars","Mostra su tutte le barre delle applicazioni"},
            {"pt|alltaskbars","Mostrar em todas as barras de tarefas"}, {"zh|alltaskbars","在所有任务栏显示"},
            {"ja|alltaskbars","すべてのタスクバーに表示"}, {"ko|alltaskbars","모든 작업 표시줄에 표시"}
        };
        static readonly Dictionary<string,string[]> words=new Dictionary<string,string[]> {
            {"en", Split("Settings|Show on taskbar|Refresh now|Exit|Station connection and display|Get keys|Access Key|Secret Key|Serial number|Region|Capacity, Wh|Demo mode|Leave the serial number blank to find a station automatically. Capacity is used if the station does not report time. Keys are encrypted.|Save|Cancel|Enter capacity in Wh or 0.|Both keys are required for cloud access.|Could not save settings.|EcoFlow Widget is already running. Check the system tray.|Open developer-eu.ecoflow.com in your browser.|EcoFlow API error {0}. Check the keys and region.|No devices in the EcoFlow account.|Could not read the device list.|This model's data fields were not recognized.|Cannot reach EcoFlow.|EcoFlow: HTTP {0}.|Demo|Until charged|Until empty|W|h|min|kW")},
            {"ru", Split("Настройки|Показывать на панели задач|Обновить сейчас|Выход|Подключение и отображение станции|Получить ключи|Access Key|Secret Key|Серийный номер|Регион|Ёмкость, Вт·ч|Демонстрационный режим|Оставьте серийный номер пустым для автоматического поиска. Ёмкость нужна, если станция не передаёт время. Ключи хранятся зашифрованными.|Сохранить|Отмена|Укажите ёмкость в Вт·ч или 0.|Для облака нужны оба ключа.|Не удалось сохранить настройки.|EcoFlow Widget уже запущен. Проверьте трей.|Откройте developer-eu.ecoflow.com в браузере.|Ошибка API EcoFlow {0}. Проверьте ключи и регион.|В аккаунте EcoFlow нет устройств.|Не удалось прочитать список устройств.|Поля этой модели не распознаны.|Нет связи с EcoFlow.|EcoFlow: HTTP {0}.|Демо|До зарядки|До разряда|Вт|ч|мин|кВт")},
            {"uk", Split("Налаштування|Показувати на панелі завдань|Оновити зараз|Вихід|Підключення та відображення станції|Отримати ключі|Access Key|Secret Key|Серійний номер|Регіон|Ємність, Вт·год|Демонстраційний режим|Залиште серійний номер порожнім для автоматичного пошуку. Ємність потрібна, якщо станція не передає час. Ключі зберігаються зашифрованими.|Зберегти|Скасувати|Вкажіть ємність у Вт·год або 0.|Для хмари потрібні обидва ключі.|Не вдалося зберегти налаштування.|EcoFlow Widget уже запущено. Перевірте трей.|Відкрийте developer-eu.ecoflow.com у браузері.|Помилка API EcoFlow {0}. Перевірте ключі та регіон.|В обліковому записі немає пристроїв.|Не вдалося прочитати список пристроїв.|Поля цієї моделі не розпізнано.|Немає зв’язку з EcoFlow.|EcoFlow: HTTP {0}.|Демо|До заряджання|До розряджання|Вт|год|хв|кВт")},
            {"de", Split("Einstellungen|In der Taskleiste anzeigen|Jetzt aktualisieren|Beenden|Verbindung und Anzeige der Station|Schlüssel abrufen|Access Key|Secret Key|Seriennummer|Region|Kapazität, Wh|Demomodus|Die Seriennummer kann für die automatische Suche leer bleiben. Die Kapazität wird benötigt, wenn die Station keine Zeit meldet. Schlüssel werden verschlüsselt.|Speichern|Abbrechen|Kapazität in Wh oder 0 eingeben.|Beide Schlüssel werden benötigt.|Einstellungen konnten nicht gespeichert werden.|EcoFlow Widget läuft bereits. Siehe Infobereich.|Öffnen Sie developer-eu.ecoflow.com im Browser.|EcoFlow-API-Fehler {0}. Schlüssel und Region prüfen.|Keine Geräte im EcoFlow-Konto.|Geräteliste konnte nicht gelesen werden.|Datenfelder dieses Modells wurden nicht erkannt.|Keine Verbindung zu EcoFlow.|EcoFlow: HTTP {0}.|Demo|Bis geladen|Bis entladen|W|h|min|kW")},
            {"fr", Split("Paramètres|Afficher dans la barre des tâches|Actualiser|Quitter|Connexion et affichage de la station|Obtenir les clés|Access Key|Secret Key|Numéro de série|Région|Capacité, Wh|Mode démo|Laissez le numéro de série vide pour une recherche automatique. La capacité sert au calcul si la station ne fournit pas le temps. Les clés sont chiffrées.|Enregistrer|Annuler|Saisissez la capacité en Wh ou 0.|Les deux clés sont nécessaires.|Impossible d’enregistrer les paramètres.|EcoFlow Widget est déjà lancé. Vérifiez la zone de notification.|Ouvrez developer-eu.ecoflow.com dans le navigateur.|Erreur API EcoFlow {0}. Vérifiez les clés et la région.|Aucun appareil dans le compte EcoFlow.|Impossible de lire la liste des appareils.|Les champs de ce modèle ne sont pas reconnus.|Connexion à EcoFlow impossible.|EcoFlow : HTTP {0}.|Démo|Avant charge complète|Avant décharge|W|h|min|kW")},
            {"es", Split("Configuración|Mostrar en la barra de tareas|Actualizar ahora|Salir|Conexión y visualización de la estación|Obtener claves|Access Key|Secret Key|Número de serie|Región|Capacidad, Wh|Modo demostración|Deje el número de serie vacío para la búsqueda automática. La capacidad se usa si la estación no informa del tiempo. Las claves se cifran.|Guardar|Cancelar|Introduzca la capacidad en Wh o 0.|Se necesitan ambas claves.|No se pudo guardar la configuración.|EcoFlow Widget ya está en ejecución. Revise la bandeja.|Abra developer-eu.ecoflow.com en el navegador.|Error de API EcoFlow {0}. Revise las claves y la región.|No hay dispositivos en la cuenta EcoFlow.|No se pudo leer la lista de dispositivos.|No se reconocieron los campos de este modelo.|Sin conexión con EcoFlow.|EcoFlow: HTTP {0}.|Demo|Hasta carga completa|Hasta descarga|W|h|min|kW")},
            {"pl", Split("Ustawienia|Pokaż na pasku zadań|Odśwież teraz|Zakończ|Połączenie i wyświetlanie stacji|Pobierz klucze|Access Key|Secret Key|Numer seryjny|Region|Pojemność, Wh|Tryb demonstracyjny|Pozostaw numer seryjny pusty, aby znaleźć stację automatycznie. Pojemność jest używana, gdy stacja nie podaje czasu. Klucze są szyfrowane.|Zapisz|Anuluj|Podaj pojemność w Wh lub 0.|Wymagane są oba klucze.|Nie udało się zapisać ustawień.|EcoFlow Widget już działa. Sprawdź zasobnik systemowy.|Otwórz developer-eu.ecoflow.com w przeglądarce.|Błąd API EcoFlow {0}. Sprawdź klucze i region.|Brak urządzeń na koncie EcoFlow.|Nie udało się odczytać listy urządzeń.|Nie rozpoznano pól tego modelu.|Brak połączenia z EcoFlow.|EcoFlow: HTTP {0}.|Demo|Do naładowania|Do rozładowania|W|godz.|min|kW")},
            {"it", Split("Impostazioni|Mostra sulla barra delle applicazioni|Aggiorna ora|Esci|Connessione e visualizzazione della stazione|Ottieni chiavi|Access Key|Secret Key|Numero di serie|Regione|Capacità, Wh|Modalità demo|Lascia vuoto il numero di serie per la ricerca automatica. La capacità serve se la stazione non comunica il tempo. Le chiavi sono cifrate.|Salva|Annulla|Inserisci la capacità in Wh o 0.|Sono necessarie entrambe le chiavi.|Impossibile salvare le impostazioni.|EcoFlow Widget è già in esecuzione. Controlla l’area di notifica.|Apri developer-eu.ecoflow.com nel browser.|Errore API EcoFlow {0}. Controlla chiavi e regione.|Nessun dispositivo nell’account EcoFlow.|Impossibile leggere l’elenco dei dispositivi.|Campi del modello non riconosciuti.|Nessuna connessione a EcoFlow.|EcoFlow: HTTP {0}.|Demo|Alla carica completa|Alla scarica|W|h|min|kW")},
            {"pt", Split("Configurações|Mostrar na barra de tarefas|Atualizar agora|Sair|Conexão e exibição da estação|Obter chaves|Access Key|Secret Key|Número de série|Região|Capacidade, Wh|Modo demonstração|Deixe o número de série vazio para busca automática. A capacidade é usada se a estação não informar o tempo. As chaves são criptografadas.|Salvar|Cancelar|Informe a capacidade em Wh ou 0.|As duas chaves são necessárias.|Não foi possível salvar as configurações.|EcoFlow Widget já está em execução. Verifique a bandeja.|Abra developer-eu.ecoflow.com no navegador.|Erro da API EcoFlow {0}. Verifique as chaves e a região.|Nenhum dispositivo na conta EcoFlow.|Não foi possível ler a lista de dispositivos.|Campos deste modelo não reconhecidos.|Sem conexão com EcoFlow.|EcoFlow: HTTP {0}.|Demo|Até carregar|Até descarregar|W|h|min|kW")},
            {"zh", Split("设置|在任务栏显示|立即刷新|退出|电源站连接与显示|获取密钥|Access Key|Secret Key|序列号|区域|容量，Wh|演示模式|序列号留空可自动查找设备。设备未提供时间时使用容量估算。密钥已加密存储。|保存|取消|请输入容量（Wh）或 0。|需要输入两个密钥。|无法保存设置。|EcoFlow Widget 已在运行，请查看系统托盘。|请在浏览器中打开 developer-eu.ecoflow.com。|EcoFlow API 错误 {0}，请检查密钥和区域。|EcoFlow 账户中没有设备。|无法读取设备列表。|无法识别此型号的数据字段。|无法连接 EcoFlow。|EcoFlow：HTTP {0}。|演示|距离充满|距离放完|W|小时|分钟|千瓦")},
            {"ja", Split("設定|タスクバーに表示|今すぐ更新|終了|電源ステーションの接続と表示|キーを取得|Access Key|Secret Key|シリアル番号|地域|容量（Wh）|デモモード|シリアル番号を空欄にすると自動検索します。時間が取得できない場合は容量を使用します。キーは暗号化されます。|保存|キャンセル|容量を Wh または 0 で入力してください。|両方のキーが必要です。|設定を保存できませんでした。|EcoFlow Widget は起動済みです。通知領域を確認してください。|ブラウザーで developer-eu.ecoflow.com を開いてください。|EcoFlow API エラー {0}。キーと地域を確認してください。|EcoFlow アカウントに機器がありません。|機器一覧を読み取れませんでした。|この機種のデータ項目を認識できません。|EcoFlow に接続できません。|EcoFlow: HTTP {0}。|デモ|充電完了まで|放電完了まで|W|時間|分|kW")},
            {"ko", Split("설정|작업 표시줄에 표시|지금 새로 고침|종료|전원 스테이션 연결 및 표시|키 가져오기|Access Key|Secret Key|일련번호|지역|용량(Wh)|데모 모드|일련번호를 비워 두면 자동 검색합니다. 시간이 없을 때 용량으로 계산합니다. 키는 암호화됩니다.|저장|취소|용량을 Wh 또는 0으로 입력하세요.|두 키가 모두 필요합니다.|설정을 저장할 수 없습니다.|EcoFlow Widget이 이미 실행 중입니다. 알림 영역을 확인하세요.|브라우저에서 developer-eu.ecoflow.com을 여세요.|EcoFlow API 오류 {0}. 키와 지역을 확인하세요.|EcoFlow 계정에 장치가 없습니다.|장치 목록을 읽을 수 없습니다.|이 모델의 데이터 필드를 인식하지 못했습니다.|EcoFlow에 연결할 수 없습니다.|EcoFlow: HTTP {0}.|데모|충전 완료까지|방전 완료까지|W|시간|분|kW")}
        };
        static string[] Split(string s) { return s.Split('|'); }
        [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
        static extern bool GetUserPreferredUILanguages(uint flags, out uint count, IntPtr buffer, ref uint size);
        public static string Language { get; private set; }
        static L() { Reload(); }
        public static void Reload() {
            string name=CultureInfo.CurrentUICulture.Name;
            try {
                uint count, size=0;
                GetUserPreferredUILanguages(8,out count,IntPtr.Zero,ref size);
                if (size > 0 && size < 4096) {
                    IntPtr p=Marshal.AllocHGlobal((int)size*2);
                    try { if (GetUserPreferredUILanguages(8,out count,p,ref size)) name=Marshal.PtrToStringUni(p) ?? name; }
                    finally { Marshal.FreeHGlobal(p); }
                }
            } catch (EntryPointNotFoundException) { }
            string lang=name.Split('-')[0].ToLowerInvariant();
            Language=words.ContainsKey(lang) && words[lang].Length == keys.Length ? lang : "en";
        }
        public static string T(string key) {
            int i=Array.IndexOf(keys,key);
            if (i < 0) { string value; return extra.TryGetValue(Language+"|"+key,out value) ? value : key; }
            return words[Language][i];
        }
        public static string F(string key, object value) { return String.Format(CultureInfo.CurrentCulture,T(key),value); }
    }
}
