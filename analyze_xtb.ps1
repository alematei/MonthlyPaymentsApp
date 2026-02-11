Add-Type -Path 'C:\Users\alexandruma\.nuget\packages\closedxml\0.104.2\lib\net6.0\ClosedXML.dll'
Add-Type -Path 'C:\Users\alexandruma\.nuget\packages\documentformat.openxml\3.2.0\lib\net8.0\DocumentFormat.OpenXml.dll'

$filePath = 'C:\Users\alexandruma\Downloads\account_1718867_en_xlsx_2024-12-31_2026-01-02.xlsx'

try {
    $workbook = New-Object ClosedXML.Excel.XLWorkbook($filePath)
    Write-Host "=== XTB Excel File Analysis ==="
    Write-Host ""

    foreach ($sheet in $workbook.Worksheets) {
        Write-Host "========================================="
        Write-Host "Sheet: $($sheet.Name)"
        Write-Host "========================================="

        $rowCount = $sheet.LastRowUsed().RowNumber()
        $colCount = $sheet.LastColumnUsed().ColumnNumber()

        Write-Host "Rows: $rowCount, Columns: $colCount"
        Write-Host ""

        # Get first 15 rows to see structure
        Write-Host "First rows:"
        for ($row = 1; $row -le [Math]::Min(15, $rowCount); $row++) {
            $rowData = @()
            for ($col = 1; $col -le [Math]::Min(15, $colCount); $col++) {
                $cell = $sheet.Cell($row, $col)
                $val = $cell.Value.ToString()
                if ($val.Length -gt 20) { $val = $val.Substring(0, 20) + "..." }
                $rowData += $val
            }
            Write-Host "Row $row`: $($rowData -join ' | ')"
        }
        Write-Host ""
    }
    $workbook.Dispose()
} catch {
    Write-Host "Error: $_"
}
