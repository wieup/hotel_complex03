using HotelComplexApp.Models;

namespace HotelComplexApp.Services;

public record ReadyQuery(string Title, string Sql, bool UsesPeriod, string? NumberLabel, string Hint,
    string? TextLabel = null, bool TextOptional = false)
{
    public override string ToString() => Title;
}

public static class ReadyQueries
{
    public static readonly List<ReadyQuery> All = new()
    {
        new ReadyQuery(" Свой запрос (ввод вручную) ", "", false, null,
            "Введите запрос на языке SQL в поле ниже и нажмите «Выполнить». Разрешены только запросы SELECT."),

        new ReadyQuery("1. Фирмы, забронировавшие не менее N мест за период", """
            SELECT le.abbreviation || ' ' || le.name AS "Организация",
                   SUM(r.people_count) AS "Забронировано мест",
                   COUNT(DISTINCT r.id_reservation) AS "Бронирований"
            FROM legal_entity le
            JOIN contract c ON c.id_legalentity = le.id_legalentity
            JOIN contract_reservation cr ON cr.id_contract = c.id_contract
            JOIN reservation r ON r.id_reservation = cr.id_reservation
            WHERE r.booking_date BETWEEN @from AND @to
              AND r.status <> 'отменено'
            GROUP BY le.id_legalentity, le.abbreviation, le.name
            HAVING SUM(r.people_count) >= @n
            ORDER BY SUM(r.people_count) DESC
            """, true, "Минимум мест", "Период считается по дате бронирования. Число строк внизу - это общее число фирм."),

        new ReadyQuery("2. Недовольные клиенты и их жалобы за период", """
            SELECT COALESCE(np.last_name || ' ' || np.first_name, le.abbreviation || ' ' || le.name) AS "Клиент",
                   c.phone AS "Телефон",
                   cp.complaint_date AS "Дата",
                   cp.complaint_text AS "Жалоба",
                   cp.status::text AS "Статус"
            FROM complaint cp
            JOIN client c ON c.id_client = cp.id_client
            LEFT JOIN natural_person np ON np.id_client = c.id_client
            LEFT JOIN legal_entity le ON le.id_client = c.id_client
            WHERE cp.complaint_date BETWEEN @from AND @to
            ORDER BY cp.complaint_date DESC
            """, true, null, "Если пусто, добавьте жалобы в «Обслуживание → Жалобы»."),

        new ReadyQuery("3. Дополнительные услуги за период: количество и сумма", """
            SELECT s.name AS "Услуга",
                   COUNT(*) AS "Раз оказана",
                   SUM(s.price) AS "Сумма"
            FROM client_services cs
            JOIN service s ON s.id_service = cs.id_service
            WHERE cs.service_date BETWEEN @from AND @to
              AND s.service_type = 'Платная'
            GROUP BY s.id_service, s.name
            ORDER BY SUM(s.price) DESC
            """, true, null, "Период считается по дате оказания услуги."),

        new ReadyQuery("4. Постоялец: сколько раз жил, в каких номерах, когда и на какую сумму", """
            SELECT np.last_name || ' ' || np.first_name || COALESCE(' ' || np.patronymic, '') AS "Постоялец",
                   h.name AS "Гостиница",
                   rm.room_number AS "Номер",
                   r.check_in_date AS "Заезд",
                   r.check_out_date AS "Выезд",
                   rm.price * (r.check_out_date - r.check_in_date) AS "Счёт за проживание"
            FROM natural_person np
            JOIN reservation_guest rg ON rg.id_naturalperson = np.id_naturalperson
            JOIN reservation r ON r.id_reservation = rg.id_reservation
            JOIN reservation_room rr ON rr.id_reservation = r.id_reservation
            JOIN room rm ON rm.id_room = rr.id_room
            JOIN hotel h ON h.id_hotel = rm.id_hotel
            WHERE r.status IN ('заселено', 'завершено')
              AND np.last_name ILIKE '%' || @s || '%'
            ORDER BY np.last_name, r.check_in_date
            """, false, null, "Введите фамилию или её часть. Число визитов равно числу строк внизу.", "Фамилия"),

        new ReadyQuery("5. Конкретный номер: характеристики и на какое время он свободен", """
            SELECT h.name AS "Гостиница",
                   rm.room_number AS "Номер",
                   rm.floor AS "Этаж",
                   rm.capacity::text AS "Вместимость",
                   rm.price AS "Цена за сутки",
                   CASE WHEN EXISTS (
                            SELECT 1 FROM reservation_room rr
                            JOIN reservation r ON r.id_reservation = rr.id_reservation
                            WHERE rr.id_room = rm.id_room
                              AND r.status IN ('забронировано', 'заселено')
                              AND CURRENT_DATE >= r.check_in_date AND CURRENT_DATE < r.check_out_date)
                        THEN 'Сейчас занят' ELSE 'Сейчас свободен' END AS "Состояние",
                   (SELECT MIN(r.check_in_date)
                      FROM reservation_room rr
                      JOIN reservation r ON r.id_reservation = rr.id_reservation
                     WHERE rr.id_room = rm.id_room
                       AND r.status IN ('забронировано', 'заселено')
                       AND r.check_in_date >= CURRENT_DATE) AS "Ближайшая бронь с"
            FROM room rm
            JOIN hotel h ON h.id_hotel = rm.id_hotel
            WHERE rm.room_number = @n
            ORDER BY h.name
            """, false, "Номер комнаты", "Если ближайшей брони нет, поле пустое: номер свободен на неопределенный срок. Номер комнаты уникален только в пределах гостиницы.")
    };
}