-- shortcut: Name has no unique constraint; run without concurrent box creation.
START TRANSACTION;

INSERT INTO `box` (`Name`, `Used`, `CreatedAt`, `UpdatedAt`)
WITH RECURSIVE box_numbers AS (
    SELECT 7 AS number
    UNION ALL
    SELECT number + 1
    FROM box_numbers
    WHERE number < 1000
)
SELECT CONCAT('BOX-', number), 0, NOW(6), NOW(6)
FROM box_numbers
WHERE NOT EXISTS (
    SELECT 1
    FROM `box` AS existing
    WHERE existing.`Name` = CONCAT('BOX-', number)
);

SELECT ROW_COUNT() AS InsertedBoxes;

-- Expected: 1, meaning all 994 requested names exist.
SELECT COUNT(DISTINCT `Name`) = 994 AS AllExpectedBoxesExist
FROM `box`
WHERE `Name` REGEXP '^BOX-([7-9]|[1-9][0-9]{1,2}|1000)$';

COMMIT;
