$ErrorActionPreference = 'Stop'
$audio = Join-Path $PSScriptRoot '../Resources/Audio'
New-Item -ItemType Directory -Path $audio -Force | Out-Null
$sounds = [ordered]@{
    step = '0.18*sin(2*PI*(165*t-270*t*t))*exp(-43*t)'
    push = '(0.25*sin(2*PI*(82*t-50*t*t))+0.055*sin(2*PI*486*t))*exp(-14*t)'
    activate = '0.19*(sin(2*PI*440*t)+0.45*sin(2*PI*660*t))*exp(-11*t)'
    door = '0.22*(sin(2*PI*(84*t+42*t*t))+0.35*sin(2*PI*131*t))*exp(-5*t)'
    countdown = '0.18*sin(2*PI*950*t)*exp(-22*t)'
    failure = '0.24*(sin(2*PI*(255*t-110*t*t))+0.4*sin(2*PI*(181*t-54*t*t)))*exp(-5*t)'
    clear = '0.12*(sin(2*PI*523.25*t)+sin(2*PI*659.25*t)+sin(2*PI*783.99*t))*exp(-4*t)'
}
foreach ($name in $sounds.Keys) {
    $expression = 'aevalsrc=' + $sounds[$name] + ':s=44100:d=0.85'
    & ffmpeg -v error -y -f lavfi -i $expression -c:a pcm_s16le (Join-Path $audio "$name.wav")
    if ($LASTEXITCODE) { throw "Audio generation failed for $name" }
}
$expression = 'aevalsrc=0.095*sin(2*PI*48*t)*(0.6+0.4*cos(2*PI*t/8))+0.035*sin(2*PI*72*t)+0.016*sin(2*PI*121*t)*(0.6+0.4*cos(2*PI*t/4)):s=44100:d=8'
& ffmpeg -v error -y -f lavfi -i $expression -c:a libvorbis -q:a 5 (Join-Path $audio 'ambience.ogg')
if ($LASTEXITCODE) { throw 'Ambience generation failed' }
