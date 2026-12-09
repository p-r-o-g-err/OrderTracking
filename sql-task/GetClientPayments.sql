CREATE FUNCTION GetClientPayments
(
    @ClientId bigint,
    @Sd date,
    @Ed date
)
RETURNS @Result TABLE
(
    Dt date,
    Amount money
)
AS
BEGIN
    WITH Dates AS
    (
        SELECT @Sd AS Dt WHERE @Sd <= @Ed 
        UNION ALL 
        SELECT DATEADD(DAY, 1, Dt) FROM Dates WHERE Dt < @Ed
    ),
    Payments AS
    (
        SELECT
            CAST(Dt AS DATE) AS Dt,
            SUM(Amount) AS Amount
        FROM client.Payments
        WHERE ClientId = @ClientId
          AND Dt >= @Sd
          AND Dt < DATEADD(DAY, 1, @Ed)
        GROUP BY CAST(Dt AS DATE)
    )
    INSERT INTO @Result (Dt, Amount)
    SELECT
        d.Dt,
        ISNULL(p.Amount, 0)
    FROM Dates d
    LEFT JOIN Payments p ON p.Dt = d.Dt
    OPTION (MAXRECURSION 0);

    RETURN;
END;