<?php
// APOCALYPSE VR — Real-Time Live Screen Share Frame Relay
header('Access-Control-Allow-Origin: *');
header('Access-Control-Allow-Methods: GET, POST, PUT, OPTIONS');
header('Access-Control-Allow-Headers: Content-Type');

if ($_SERVER['REQUEST_METHOD'] === 'OPTIONS') {
    http_response_code(204);
    exit;
}

$room = isset($_GET['room']) ? strtoupper(preg_replace('/[^A-Za-z0-9]/', '', $_GET['room'])) : '';
if (strlen($room) < 4 || strlen($room) > 12) {
    http_response_code(400);
    header('Content-Type: text/plain');
    echo 'Invalid room code';
    exit;
}

$dir = sys_get_temp_dir() . '/apoc_live';
if (!is_dir($dir)) {
    @mkdir($dir, 0777, true);
}
$file = $dir . '/' . $room . '.jpg';

if ($_SERVER['REQUEST_METHOD'] === 'POST' || $_SERVER['REQUEST_METHOD'] === 'PUT') {
    $data = file_get_contents('php://input');
    if ($data === false || strlen($data) < 64 || strlen($data) > 600000) {
        http_response_code(400);
        exit;
    }
    $tmp = $file . '.' . uniqid('', true) . '.tmp';
    file_put_contents($tmp, $data);
    @rename($tmp, $file);
    http_response_code(204);
    exit;
}

// GET latest frame
if (!file_exists($file) || (time() - filemtime($file)) > 15) {
    http_response_code(204);
    header('Cache-Control: no-store, no-cache, must-revalidate');
    exit;
}

header('Content-Type: image/jpeg');
header('Cache-Control: no-store, no-cache, must-revalidate, max-age=0');
header('Pragma: no-cache');
readfile($file);
