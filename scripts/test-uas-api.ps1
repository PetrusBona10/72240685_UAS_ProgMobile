param(
    [int]$Port = 5087
)

$ErrorActionPreference = 'Stop'
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$apiProject = Join-Path $projectRoot 'AcademicApi/AcademicApi.csproj'
$apiDll = Join-Path $projectRoot 'AcademicApi/bin/Debug/net10.0/AcademicApi.dll'
$testDb = Join-Path $projectRoot 'AcademicApi/test-uas.db'
$baseUrl = "http://127.0.0.1:$Port"
$results = [System.Collections.Generic.List[object]]::new()
$apiProcess = $null

function Start-TestApi {
    $startInfo = [System.Diagnostics.ProcessStartInfo]::new('dotnet')
    $startInfo.WorkingDirectory = $projectRoot
    $startInfo.UseShellExecute = $false
    $startInfo.CreateNoWindow = $true
    $startInfo.Arguments = "`"$apiDll`""
    $startInfo.RedirectStandardOutput = $true
    $startInfo.RedirectStandardError = $true
    $startInfo.Environment['ASPNETCORE_ENVIRONMENT'] = 'Development'
    $startInfo.Environment['ASPNETCORE_URLS'] = $baseUrl
    $startInfo.Environment['ConnectionStrings__AcademicDb'] = "Data Source=$testDb"
    $process = [System.Diagnostics.Process]::Start($startInfo)
    $script:apiProcess = $process
    $script:apiStdout = $process.StandardOutput.ReadToEndAsync()
    $script:apiStderr = $process.StandardError.ReadToEndAsync()
    for ($attempt = 0; $attempt -lt 60; $attempt++) {
        if ($process.HasExited) { throw 'API test berhenti saat startup.' }
        try {
            Invoke-WebRequest -Uri "$baseUrl/openapi/v1.json" -TimeoutSec 1 -UseBasicParsing | Out-Null
            return $process
        } catch { Start-Sleep -Milliseconds 500 }
    }
    $details = ''
    if ($process.HasExited) {
        $details = " STDOUT: $($script:apiStdout.GetAwaiter().GetResult()) STDERR: $($script:apiStderr.GetAwaiter().GetResult())"
    }
    throw "API test tidak siap dalam 30 detik.$details"
}

function Stop-TestApi([System.Diagnostics.Process]$process) {
    if ($null -ne $process -and -not $process.HasExited) {
        $process.Kill()
        $process.WaitForExit()
        $process.Dispose()
    }
}

function Invoke-Api([string]$Method, [string]$Path, $Body = $null) {
    $parameters = @{ Uri = "$baseUrl$Path"; Method = $Method; TimeoutSec = 10 }
    if ($null -ne $Body) {
        $parameters.ContentType = 'application/json'
        $parameters.Body = if ($Body -is [string]) { $Body } else { ConvertTo-Json -InputObject $Body -Depth 10 -Compress }
    }
    try {
        $parameters.UseBasicParsing = $true
        $response = Invoke-WebRequest @parameters
        $content = if ([string]::IsNullOrWhiteSpace($response.Content)) { $null } else { $response.Content | ConvertFrom-Json }
        return @{ Status = [int]$response.StatusCode; Data = $content; Raw = $response.Content }
    } catch {
        $status = 0
        $raw = ''
        if ($_.Exception.Response) {
            $status = [int]$_.Exception.Response.StatusCode
            try {
                $reader = [System.IO.StreamReader]::new($_.Exception.Response.GetResponseStream())
                $raw = $reader.ReadToEnd()
                $reader.Dispose()
            } catch { }
        }
        $content = $null
        try { if ($raw) { $content = $raw | ConvertFrom-Json } } catch { }
        return @{ Status = $status; Data = $content; Raw = $raw }
    }
}

function Record-Scenario([string]$Name, [string]$Actual, [bool]$Passed) {
    $results.Add([pscustomobject]@{
        Skenario = $Name
        'Status didapat' = $Actual
        Hasil = if ($Passed) { 'LULUS' } else { 'GAGAL' }
    })
}

function Check-Scenario([string]$Name, $Response, [int[]]$Expected) {
    $actual = [string]$Response.Status
    $passed = $Expected -contains $Response.Status
    Record-Scenario $Name $actual $passed
    if (-not $passed) { throw "$Name gagal: status $actual, diharapkan $($Expected -join ' atau '). Pesan: $($Response.Raw)" }
}

function Invoke-ConcurrentApi([string]$Path, [object[]]$Bodies) {
    $runId = [guid]::NewGuid().ToString('N')
    $gatePath = Join-Path $env:TEMP "uas-api-gate-$runId"
    $jobs = [System.Collections.Generic.List[System.Management.Automation.Job]]::new()
    $readyPaths = [System.Collections.Generic.List[string]]::new()

    try {
        for ($index = 0; $index -lt $Bodies.Count; $index++) {
            $readyPath = Join-Path $env:TEMP "uas-api-ready-$runId-$index"
            $readyPaths.Add($readyPath)
            $bodyJson = ConvertTo-Json -InputObject $Bodies[$index] -Depth 10 -Compress
            $jobs.Add((Start-Job -ArgumentList $baseUrl, $Path, $bodyJson, $gatePath, $readyPath -ScriptBlock {
                param($requestBaseUrl, $requestPath, $requestBody, $requestGatePath, $requestReadyPath)

                Set-Content -LiteralPath $requestReadyPath -Value 'ready'
                while (-not (Test-Path -LiteralPath $requestGatePath)) {
                    Start-Sleep -Milliseconds 10
                }

                try {
                    $response = Invoke-WebRequest -Uri "$requestBaseUrl$requestPath" -Method POST `
                        -ContentType 'application/json' -Body $requestBody -TimeoutSec 20 -UseBasicParsing
                    [pscustomobject]@{ Status = [int]$response.StatusCode }
                }
                catch {
                    $status = 0
                    if ($_.Exception.Response) {
                        $status = [int]$_.Exception.Response.StatusCode
                    }

                    [pscustomobject]@{ Status = $status }
                }
            }))
        }

        $readyDeadline = [DateTime]::UtcNow.AddSeconds(20)
        while ([DateTime]::UtcNow -lt $readyDeadline) {
            $notReadyPaths = @($readyPaths | Where-Object { -not (Test-Path -LiteralPath $_) })
            if ($notReadyPaths.Count -eq 0) {
                break
            }

            Start-Sleep -Milliseconds 20
        }

        $notReadyPaths = @($readyPaths | Where-Object { -not (Test-Path -LiteralPath $_) })
        if ($notReadyPaths.Count -gt 0) {
            throw 'Worker paralel tidak mencapai barrier dalam 20 detik.'
        }

        Set-Content -LiteralPath $gatePath -Value 'start'
        $null = Wait-Job -Job $jobs -Timeout 25
        if (@($jobs | Where-Object State -ne 'Completed').Count -gt 0) {
            throw 'Request paralel tidak selesai dalam 25 detik.'
        }

        return @($jobs | Receive-Job | ForEach-Object { [int]$_.Status })
    }
    finally {
        foreach ($job in $jobs) {
            if ($job.State -eq 'Running') {
                Stop-Job -Job $job -ErrorAction SilentlyContinue
            }

            Remove-Job -Job $job -Force -ErrorAction SilentlyContinue
        }

        foreach ($path in $readyPaths) {
            Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
        }

        Remove-Item -LiteralPath $gatePath -Force -ErrorAction SilentlyContinue
    }
}

function New-JadwalBody([int]$DosenId, [string]$Tanggal, [string]$Mulai = '09:00:00', [string]$Selesai = '10:00:00', [string]$Metode = 'TatapMuka') {
    return @{ dosenId = $DosenId; tanggal = $Tanggal; jamMulai = $Mulai; jamSelesai = $Selesai; metode = $Metode; lokasi = 'Ruang Uji'; keterangan = 'Skenario otomatis' }
}

function New-KonsultasiBody([int]$MahasiswaId, [int]$JadwalId) {
    return @{ mahasiswaId = $MahasiswaId; jadwalKonsultasiId = $JadwalId; topik = 'Topik pengujian'; deskripsi = 'Deskripsi pengujian API.' }
}

try {
    if (-not (Test-Path $apiDll)) {
        & dotnet build $apiProject --no-restore
        if ($LASTEXITCODE -ne 0) { throw 'Build API gagal.' }
    }
    if (Test-Path $testDb) { Remove-Item -LiteralPath $testDb -Force }
    Remove-Item -LiteralPath "$testDb-wal", "$testDb-shm" -Force -ErrorAction SilentlyContinue
    $apiProcess = Start-TestApi

    $openapi = Invoke-Api GET '/openapi/v1.json'
    $openApiPaths = $openapi.Data.paths.PSObject.Properties.Name
    $expectedPaths = @('/api/jadwal-konsultasi', '/api/jadwal-konsultasi/{id}', '/api/konsultasi/{id}/setujui', '/api/konsultasi/{id}/tolak', '/api/konsultasi/{id}/selesaikan', '/api/konsultasi/{id}/check-in')
    $missingPaths = @($expectedPaths | Where-Object { $_ -notin $openApiPaths })
    if ($missingPaths.Count) { throw "OpenAPI tidak menampilkan endpoint: $($missingPaths -join ', ')" }

    $dosenResponse = Invoke-Api GET '/api/dosen'
    Check-Scenario 'T01 daftar dosen/mahasiswa dari API' $dosenResponse @(200)
    $dosen = @($dosenResponse.Data)
    $mahasiswaResponse = Invoke-Api GET '/api/mahasiswa'
    Check-Scenario 'T01 daftar mahasiswa dari API' $mahasiswaResponse @(200)
    $mahasiswa = @($mahasiswaResponse.Data)
    $testDosen = $null
    $waliMahasiswa = @()
    foreach ($candidate in $dosen) {
        $candidateMahasiswa = @($mahasiswa | Where-Object { $_.dosenId -eq $candidate.dosenId })
        if ($candidateMahasiswa.Count -ge 2) {
            $testDosen = $candidate
            $waliMahasiswa = $candidateMahasiswa
            break
        }
    }
    if ($null -eq $testDosen) { throw 'Seed harus memiliki dosen dengan sedikitnya dua mahasiswa bimbingan.' }
    $otherDosen = @($dosen | Where-Object { $_.dosenId -ne $testDosen.dosenId } | Select-Object -First 1)[0]
    if ($null -eq $otherDosen) { throw 'Seed harus memiliki dosen lain untuk uji kepemilikan.' }
    $mhs1 = $waliMahasiswa | Select-Object -First 1
    $mhs2 = $waliMahasiswa | Select-Object -Skip 1 -First 1

    $nidn = "8$([DateTimeOffset]::UtcNow.ToUnixTimeSeconds().ToString().Substring(4))"
    $newDosen = Invoke-Api POST '/api/dosen' @{ nidn = $nidn; namaDosen = 'Dosen Uji API'; email = "$nidn@test.local"; prodi = 'Informatika' }
    Check-Scenario 'T02 tambah dosen valid' $newDosen @(201)
    $createdDosenId = $newDosen.Data.dosenId
    $nim = "9$([DateTimeOffset]::UtcNow.ToUnixTimeSeconds().ToString().Substring(4))"
    $newMahasiswa = Invoke-Api POST '/api/mahasiswa' @{ nim = $nim; namaMahasiswa = 'Mahasiswa Uji API'; email = "$nim@test.local"; angkatan = 2026; dosenId = $testDosen.dosenId }
    Check-Scenario 'T02 tambah mahasiswa valid' $newMahasiswa @(201)
    $createdMahasiswaId = $newMahasiswa.Data.mahasiswaId
    $invalidMahasiswa = Invoke-Api POST '/api/mahasiswa' @{ nim = ''; namaMahasiswa = ''; email = 'salah'; angkatan = 0; dosenId = 0 }
    Check-Scenario 'T03 validasi form kosong/salah format' $invalidMahasiswa @(400)
    $editMahasiswa = Invoke-Api PUT "/api/mahasiswa/$createdMahasiswaId" @{ nim = $nim; namaMahasiswa = 'Mahasiswa Uji API Edit'; email = "$nim@test.local"; angkatan = 2026; dosenId = $testDosen.dosenId }
    Check-Scenario 'T04 edit mahasiswa' $editMahasiswa @(204)
    $editDosen = Invoke-Api PUT "/api/dosen/$createdDosenId" @{ nidn = $nidn; namaDosen = 'Dosen Uji API Edit'; email = "$nidn@test.local"; prodi = 'Sistem Informasi' }
    Check-Scenario 'T04 edit dosen' $editDosen @(204)
    $deleteMahasiswa = Invoke-Api DELETE "/api/mahasiswa/$createdMahasiswaId"
    Check-Scenario 'T05 hapus dengan konfirmasi/API' $deleteMahasiswa @(204)
    $deleteDosen = Invoke-Api DELETE "/api/dosen/$createdDosenId"
    Check-Scenario 'T05 hapus dosen dengan konfirmasi/API' $deleteDosen @(204)
    $notFound = Invoke-Api GET "/api/mahasiswa/$createdMahasiswaId"
    Check-Scenario 'T06 error 404/409/400 tampil sebagai JSON message' $notFound @(404)
    if ($null -eq $notFound.Data.message) { throw 'T06 respons error tidak memiliki properti message.' }
    $navPath = Join-Path $projectRoot 'AcademicHybridApp/Components/Layout/NavMenu.razor'
    $routePages = @(
        (Join-Path $projectRoot 'AcademicHybridApp/Components/Pages/Home.razor'),
        (Join-Path $projectRoot 'AcademicHybridApp/Components/Pages/Dosen/DosenList.razor'),
        (Join-Path $projectRoot 'AcademicHybridApp/Components/Pages/Mahasiswa/MahasiswaList.razor')
    )
    $navText = Get-Content -LiteralPath $navPath -Raw
    $routeText = ($routePages | ForEach-Object { Get-Content -LiteralPath $_ -Raw }) -join "`n"
    $routingPassed = $navText.Contains('new("/dosen"') -and $navText.Contains('new("/mahasiswa"') -and $routeText -match '@page'
    Record-Scenario 'T07 navigasi bottom nav dan routing' 'route Beranda/Dosen/Mahasiswa tersedia' $routingPassed
    if (-not $routingPassed) { throw 'T07 navigasi atau deklarasi route tidak ditemukan.' }
    $siteCss = Get-Content -LiteralPath (Join-Path $projectRoot 'AcademicHybridApp/wwwroot/css/site.css') -Raw
    $responsivePassed = $siteCss -match '@media'
    Record-Scenario 'T08 aturan tampilan responsif' 'media query CSS tersedia' $responsivePassed
    if (-not $responsivePassed) { throw 'T08 aturan media query responsif tidak ditemukan.' }

    Stop-TestApi $apiProcess
    $offline = $false
    try { Invoke-WebRequest -Uri "$baseUrl/openapi/v1.json" -TimeoutSec 2 -UseBasicParsing | Out-Null } catch { $offline = $true }
    if (-not $offline) { throw 'API seharusnya tidak merespons setelah dihentikan.' }
    Record-Scenario 'T09 offline/online retry API' 'offline lalu restart' $offline
    $apiProcess = Start-TestApi
    Check-Scenario 'T09 retry setelah API online' (Invoke-Api GET '/api/dosen') @(200)

    $tanggal = (Get-Date).AddDays(8).ToString('yyyy-MM-dd')
    $jadwalValid = Invoke-Api POST '/api/jadwal-konsultasi' (New-JadwalBody $testDosen.dosenId $tanggal)
    Check-Scenario 'T10 jadwal valid' $jadwalValid @(201)
    $jadwalId = $jadwalValid.Data.jadwalKonsultasiId
    $jadwalInvalidTime = Invoke-Api POST '/api/jadwal-konsultasi' (New-JadwalBody $testDosen.dosenId $tanggal '11:00:00' '10:00:00')
    Check-Scenario 'T11 jam selesai sebelum jam mulai' $jadwalInvalidTime @(400)
    $jadwalNonWali = Invoke-Api POST '/api/jadwal-konsultasi' (New-JadwalBody $otherDosen.dosenId $tanggal)
    $jadwalNonWaliId = $jadwalNonWali.Data.jadwalKonsultasiId
    $forbidden = Invoke-Api POST '/api/konsultasi' (New-KonsultasiBody $mhs1.mahasiswaId $jadwalNonWaliId)
    Check-Scenario '403 mahasiswa memilih jadwal dosen lain' $forbidden @(403)
    $waliBooking = Invoke-Api POST '/api/konsultasi' (New-KonsultasiBody $mhs2.mahasiswaId $jadwalId)
    Check-Scenario 'T12 jadwal dosen wali' $waliBooking @(201)

    # The shared slot was consumed by T12; use a fresh available slot for this scenario.
    $jadwalPilih = Invoke-Api POST '/api/jadwal-konsultasi' (New-JadwalBody $testDosen.dosenId ((Get-Date).AddDays(8).ToString('yyyy-MM-dd')) '14:00:00' '15:00:00' 'Online')
    $booking = Invoke-Api POST '/api/konsultasi' (New-KonsultasiBody $mhs1.mahasiswaId $jadwalPilih.Data.jadwalKonsultasiId)
    Check-Scenario 'T13 pilih jadwal tersedia' $booking @(201)
    $bookingId = $booking.Data.konsultasiId
    $jadwalDuaMahasiswa = Invoke-Api POST '/api/jadwal-konsultasi' (New-JadwalBody $testDosen.dosenId ((Get-Date).AddDays(9).ToString('yyyy-MM-dd')))
    $bookingPertama = Invoke-Api POST '/api/konsultasi' (New-KonsultasiBody $mhs1.mahasiswaId $jadwalDuaMahasiswa.Data.jadwalKonsultasiId)
    $bookingKedua = Invoke-Api POST '/api/konsultasi' (New-KonsultasiBody $mhs2.mahasiswaId $jadwalDuaMahasiswa.Data.jadwalKonsultasiId)
    $twoStudentPassed = $bookingPertama.Status -eq 201 -and $bookingKedua.Status -eq 409
    Record-Scenario 'T14 dua mahasiswa pada jadwal sama' "$($bookingPertama.Status) lalu $($bookingKedua.Status)" $twoStudentPassed
    if (-not $twoStudentPassed) { throw 'T14 hasil booking tidak sesuai: booking pertama harus 201 dan kedua 409.' }

    $parallelBookingPasses = 0
    for ($round = 1; $round -le 10; $round++) {
        $parallelSchedule = Invoke-Api POST '/api/jadwal-konsultasi' `
            (New-JadwalBody $testDosen.dosenId ((Get-Date).AddDays(12 + $round).ToString('yyyy-MM-dd')) '09:00:00' '10:00:00')
        Check-Scenario "Booking paralel putaran ${round}: jadwal" $parallelSchedule @(201)
        $scheduleId = $parallelSchedule.Data.jadwalKonsultasiId
        $parallelRequests = @(
            (New-KonsultasiBody $mhs1.mahasiswaId $scheduleId),
            (New-KonsultasiBody $mhs2.mahasiswaId $scheduleId)
        )
        $parallelStatuses = @(Invoke-ConcurrentApi '/api/konsultasi' $parallelRequests | Sort-Object)
        $parallelPassed = ($parallelStatuses.Count -eq 2) -and $parallelStatuses[0] -eq 201 -and $parallelStatuses[1] -eq 409
        if ($parallelPassed) { $parallelBookingPasses++ }
        if (-not $parallelPassed) {
            Record-Scenario "Booking paralel putaran $round" ($parallelStatuses -join ', ') $false
            throw "Dua request booking bersamaan menghasilkan HTTP $($parallelStatuses -join ', '), diharapkan 201 dan 409."
        }
    }
    Record-Scenario 'Dua mahasiswa mengajukan jadwal sama bersamaan (10 putaran)' `
        "$parallelBookingPasses/10 putaran lulus" ($parallelBookingPasses -eq 10)

    $checkInNowWib = [DateTimeOffset]::UtcNow.ToOffset([TimeSpan]::FromHours(7))
    $checkInScheduleStart = $checkInNowWib.AddMinutes(20)
    if ($checkInScheduleStart.Date -ne $checkInNowWib.Date) {
        $checkInScheduleStart = $checkInNowWib.AddMinutes(8)
    }
    $checkInTimestamp = $checkInNowWib.ToString('o')
    $parallelCheckInPasses = 0
    for ($round = 1; $round -le 10; $round++) {
        $parallelCheckInSchedule = Invoke-Api POST '/api/jadwal-konsultasi' `
            (New-JadwalBody $testDosen.dosenId $checkInScheduleStart.ToString('yyyy-MM-dd') `
                $checkInScheduleStart.ToString('HH:mm:ss') $checkInScheduleStart.AddMinutes(30).ToString('HH:mm:ss'))
        Check-Scenario "Check-in paralel putaran ${round}: jadwal" $parallelCheckInSchedule @(201)
        $parallelCheckInBooking = Invoke-Api POST '/api/konsultasi' `
            (New-KonsultasiBody $mhs1.mahasiswaId $parallelCheckInSchedule.Data.jadwalKonsultasiId)
        Check-Scenario "Check-in paralel putaran ${round}: pengajuan" $parallelCheckInBooking @(201)
        $parallelCheckInApprove = Invoke-Api PUT `
            "/api/konsultasi/$($parallelCheckInBooking.Data.konsultasiId)/setujui" `
            @{ dosenId = $testDosen.dosenId }
        Check-Scenario "Check-in paralel putaran ${round}: setujui" $parallelCheckInApprove @(200)

        $parallelCheckInBody = @{
            waktuCheckIn = $checkInTimestamp
            latitude = -7.797068
            longitude = 110.370529
            akurasiLokasi = 15
        }
        $parallelCheckInStatuses = @(
            Invoke-ConcurrentApi "/api/konsultasi/$($parallelCheckInBooking.Data.konsultasiId)/check-in" `
                @($parallelCheckInBody, $parallelCheckInBody) | Sort-Object
        )
        $parallelCheckInPassed = ($parallelCheckInStatuses.Count -eq 2) -and $parallelCheckInStatuses[0] -eq 200 -and $parallelCheckInStatuses[1] -eq 409
        if ($parallelCheckInPassed) { $parallelCheckInPasses++ }
        if (-not $parallelCheckInPassed) {
            Record-Scenario "Check-in paralel putaran $round" ($parallelCheckInStatuses -join ', ') $false
            throw "Dua request check-in bersamaan menghasilkan HTTP $($parallelCheckInStatuses -join ', '), diharapkan 200 dan 409."
        }
    }
    Record-Scenario 'Dua check-in konsultasi sama bersamaan (10 putaran)' `
        "$parallelCheckInPasses/10 putaran lulus" ($parallelCheckInPasses -eq 10)

    $approved = Invoke-Api PUT "/api/konsultasi/$bookingId/setujui" @{ dosenId = $testDosen.dosenId }
    Check-Scenario 'T15 setujui' $approved @(200)
    $invalidTransition = Invoke-Api PUT "/api/konsultasi/$bookingId/tolak" @{ dosenId = $testDosen.dosenId; alasanPenolakan = 'Tidak dapat diproses.' }
    Check-Scenario 'transisi status tidak valid' $invalidTransition @(409)
    $finish = Invoke-Api PUT "/api/konsultasi/$bookingId/selesaikan" @{ dosenId = $testDosen.dosenId; catatanDosen = 'Catatan hasil konsultasi.' }
    Check-Scenario 'T17 selesaikan dengan catatan' $finish @(200)
    $finishInvalid = Invoke-Api PUT "/api/konsultasi/$bookingId/selesaikan" @{ dosenId = $testDosen.dosenId; catatanDosen = 'Ulangi.' }
    Check-Scenario 'transisi status final tidak valid' $finishInvalid @(409)

    $tolakJadwal = Invoke-Api POST '/api/jadwal-konsultasi' (New-JadwalBody $testDosen.dosenId ((Get-Date).AddDays(10).ToString('yyyy-MM-dd')))
    $tolakBooking = Invoke-Api POST '/api/konsultasi' (New-KonsultasiBody $mhs1.mahasiswaId $tolakJadwal.Data.jadwalKonsultasiId)
    $tolakTanpaAlasan = Invoke-Api PUT "/api/konsultasi/$($tolakBooking.Data.konsultasiId)/tolak" @{ dosenId = $testDosen.dosenId; alasanPenolakan = '' }
    Check-Scenario 'T16 tolak tanpa alasan' $tolakTanpaAlasan @(400)

    $now = [DateTimeOffset]::UtcNow.ToOffset([TimeSpan]::FromHours(7))
    $checkInAt = $now.AddMinutes(2)
    $today = $checkInAt.ToString('yyyy-MM-dd')
    $start = $checkInAt.ToString('HH:mm:ss')
    $end = $checkInAt.AddMinutes(4).ToString('HH:mm:ss')
    $checkInSchedule = Invoke-Api POST '/api/jadwal-konsultasi' (New-JadwalBody $testDosen.dosenId $today $start $end)
    Check-Scenario 'T20 jadwal untuk check-in' $checkInSchedule @(201)
    $checkInBooking = Invoke-Api POST '/api/konsultasi' (New-KonsultasiBody $mhs1.mahasiswaId $checkInSchedule.Data.jadwalKonsultasiId)
    Check-Scenario 'T20 pengajuan konsultasi untuk check-in' $checkInBooking @(201)
    $checkInApprove = Invoke-Api PUT "/api/konsultasi/$($checkInBooking.Data.konsultasiId)/setujui" @{ dosenId = $testDosen.dosenId }
    Check-Scenario 'T20 persiapan check-in' $checkInApprove @(200)
    $checkInBody = @{ waktuCheckIn = $checkInAt.ToString('o'); latitude = -7.797068; longitude = 110.370529; akurasiLokasi = 15 }
    $checkInFirst = Invoke-Api POST "/api/konsultasi/$($checkInBooking.Data.konsultasiId)/check-in" $checkInBody
    $checkInSecond = Invoke-Api POST "/api/konsultasi/$($checkInBooking.Data.konsultasiId)/check-in" $checkInBody
    $checkInPassed = $checkInFirst.Status -eq 200 -and $checkInSecond.Status -eq 409
    Record-Scenario 'T20 check-in dua kali' "$($checkInFirst.Status) lalu $($checkInSecond.Status)" $checkInPassed
    if (-not $checkInPassed) { throw 'T20 seharusnya menerima check-in pertama dan menolak kedua.' }

    $invalidFormat = Invoke-Api POST '/api/jadwal-konsultasi' '{"dosenId":"bukan-angka","tanggal":null,"jamMulai":"xx","jamSelesai":"xx","metode":"","lokasi":""}'
    Check-Scenario 'T26 format pesan validasi' $invalidFormat @(400)
    if ($null -eq $invalidFormat.Data.message) { throw 'T26 respons validasi tidak memiliki bentuk { message }.' }

    # Booking is final by this point; use ownership rejection on the pending seeded consultation.
    $seededPending = @((Invoke-Api GET "/api/dosen/$($testDosen.dosenId)/konsultasi").Data | Where-Object { $_.statusKonsultasi -eq 'Diajukan' })[0]
    $wrongAdvisor = Invoke-Api PUT "/api/konsultasi/$($seededPending.konsultasiId)/setujui" @{ dosenId = $otherDosen.dosenId }
    Check-Scenario '403 dosen memproses mahasiswa bukan bimbingannya' $wrongAdvisor @(403)

    $seededStatuses = Invoke-Api GET '/api/jadwal-konsultasi'
    $seededConsultations = @(
        foreach ($seedDosen in $dosen) {
            (Invoke-Api GET "/api/dosen/$($seedDosen.dosenId)/konsultasi").Data
        }
    )
    $availableSeedSchedules = @($seededStatuses.Data | Where-Object { $_.statusJadwal -eq 'Tersedia' })
    $bookedSeedSchedules = @($seededStatuses.Data | Where-Object { $_.statusJadwal -eq 'Dipesan' })
    $seedStatuses = @($seededConsultations | ForEach-Object { $_.statusKonsultasi })
    $seedMethods = @($availableSeedSchedules | ForEach-Object { $_.metode } | Select-Object -Unique)
    $missingSeedMethods = @('TatapMuka', 'Online' | Where-Object { $_ -notin $seedMethods })
    $missingSeedStatuses = @('Diajukan', 'Disetujui', 'Selesai' | Where-Object { $_ -notin $seedStatuses })
    $seedPassed = $availableSeedSchedules.Count -ge ($dosen.Count * 2) -and $bookedSeedSchedules.Count -ge 3 -and $missingSeedMethods.Count -eq 0 -and $missingSeedStatuses.Count -eq 0
    Record-Scenario 'Seed demo jadwal dan konsultasi' 'tersedia, Diajukan, Disetujui, Selesai' $seedPassed
    if (-not $seedPassed) { throw 'Seed demo tidak memiliki seluruh status yang diminta.' }

    $results | Format-Table -AutoSize | Out-Host
    if (@($results | Where-Object Hasil -eq 'GAGAL').Count -gt 0) { exit 1 }
}
catch {
    Record-Scenario 'Eksekusi skrip' $_.Exception.Message $false
    $results | Format-Table -AutoSize | Out-Host
    Write-Error $_
    exit 1
}
finally {
    Stop-TestApi $apiProcess
    foreach ($suffix in @('', '-wal', '-shm')) {
        $path = "$testDb$suffix"
        if (Test-Path $path) { Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue }
    }
}
