# Lists every Bluetooth device node with the battery level Windows keeps on it, for when a device
# doesn't show up in Battery Meter. Needs no admin rights. Run it on the machine with the device:
#   powershell -ExecutionPolicy Bypass -File bluetooth-report.ps1 > bluetooth-report.txt
#
# What to look for:
# - BTHLE\DEV_... nodes are Bluetooth LE devices; BTHENUM\DEV_... are classic ones.
# - battery= is DEVPKEY_Bluetooth_Battery, what Battery Meter reads. Empty means Windows has no level.
# - status has 0x02000000 set when Windows considers the device disconnected; Battery Meter hides those.

$batteryKey = '{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2'

Get-PnpDevice |
    Where-Object { $_.InstanceId -match '^(BTH|BTHLE|BTHLEDEVICE|BTHENUM|BTHHFENUM)\\' -or $_.Class -eq 'Bluetooth' } |
    Sort-Object InstanceId |
    ForEach-Object {
        $battery = (Get-PnpDeviceProperty -InstanceId $_.InstanceId -KeyName $batteryKey -ErrorAction SilentlyContinue).Data
        $status = (Get-PnpDeviceProperty -InstanceId $_.InstanceId -KeyName 'DEVPKEY_Device_DevNodeStatus' -ErrorAction SilentlyContinue).Data
        $present = (Get-PnpDeviceProperty -InstanceId $_.InstanceId -KeyName 'DEVPKEY_Device_IsPresent' -ErrorAction SilentlyContinue).Data
        '{0,-10} battery={1,-4} status=0x{2:X8} present={3,-5} {4}' -f $_.Class, $battery, $status, $present, $_.FriendlyName
        "           $($_.InstanceId)"
    }

"Windows $([Environment]::OSVersion.Version)"
