$ErrorActionPreference = 'Stop'
$ffmpeg = (Get-Command ffmpeg -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
$audio = Join-Path $PSScriptRoot '../Resources/Audio'
New-Item -ItemType Directory -Path $audio -Force | Out-Null

# Damped inharmonic modes give each metal impact its own resonance.
$sounds = [ordered]@{
    step = @{
        Duration = '0.15'
        Signal = '0.32*sin(2*PI*(123*t-108*t*t))*exp(-43*t)+0.16*sin(2*PI*779*t)*exp(-99*t)+0.06*sin(2*PI*1379*t)*exp(-120*t)+0.13*sin(2*PI*237*max(0,t-0.024))*exp(-66*max(0,t-0.024))'
    }
    push = @{
        Duration = '0.32'
        Signal = '(0.28*sin(2*PI*(67*t+35*t*t))+0.12*sin(2*PI*(290*t+12*sin(2*PI*17*t)))+0.05*sin(2*PI*(817*t+17*sin(2*PI*29*t))))*exp(-12*t)+0.23*sin(2*PI*105*max(0,t-0.155))*exp(-48*max(0,t-0.155))'
    }
    activate = @{
        Duration = '0.24'
        Signal = '0.13*sin(2*PI*524*t)*exp(-19*t)+0.18*sin(2*PI*782*max(0,t-0.054))*exp(-20*max(0,t-0.054))+0.06*sin(2*PI*2213*t)*exp(-100*t)'
    }
    relay = @{
        Duration = '0.18'
        Signal = '(0.19*sin(2*PI*184*t)+0.13*sin(2*PI*1109*t)+0.10*sin(2*PI*2089*t))*exp(-62*t)+0.16*sin(2*PI*643*max(0,t-0.025))*exp(-91*max(0,t-0.025))'
    }
    breaker = @{
        Duration = '0.28'
        Signal = '(0.31*sin(2*PI*(95*t-34*t*t))+0.21*sin(2*PI*489*t)+0.08*sin(2*PI*1841*t))*exp(-28*t)+0.19*sin(2*PI*175*max(0,t-0.038))*exp(-30*max(0,t-0.038))'
    }
    door = @{
        Duration = '0.80'
        Signal = '(0.30*sin(2*PI*(72*t+38*t*t))+0.10*sin(2*PI*(155*t+1.5*sin(2*PI*7*t)))+0.04*sin(2*PI*(523*t+6*sin(2*PI*18*t))))*min(1,30*t)*exp(-3.6*t)+0.28*sin(2*PI*86*max(0,t-0.58))*exp(-23*max(0,t-0.58))'
    }
    countdown = @{
        Duration = '0.17'
        Signal = '(0.22*sin(2*PI*915*t)+0.08*sin(2*PI*1830*t))*min(1,1000*t)*exp(-22*t)'
    }
    alarm = @{
        Duration = '1.10'
        Signal = '(0.23*sin(2*PI*(558*t+8*sin(2*PI*1.9*t)))+0.10*sin(2*PI*(743*t+8*sin(2*PI*1.9*t))))*min(1,24*t)*(0.57+0.43*sin(2*PI*3.5*t))*exp(-0.8*t)'
    }
    failure = @{
        Duration = '0.68'
        Signal = '(0.24*sin(2*PI*(224*t-98*t*t))+0.15*sin(2*PI*(174*t-74*t*t))+0.07*sin(2*PI*(1572*t+21*sin(2*PI*29*t))))*exp(-5*t)+0.12*sin(2*PI*76*max(0,t-0.26))*exp(-10*max(0,t-0.26))'
    }
    clear = @{
        Duration = '0.82'
        Signal = '0.17*sin(2*PI*392*t)*exp(-6*t)+0.18*sin(2*PI*523.25*max(0,t-0.105))*exp(-6*max(0,t-0.105))+0.16*sin(2*PI*659.25*max(0,t-0.215))*exp(-5*max(0,t-0.215))+0.10*sin(2*PI*783.99*max(0,t-0.320))*exp(-5*max(0,t-0.320))'
    }
}

foreach ($name in $sounds.Keys) {
    $cue = $sounds[$name]
    $expression = "aevalsrc=exprs='$($cue.Signal)':s=48000:d=$($cue.Duration)"
    # Fade down remaining tail material without flattening the transient.
    $duration = [double]::Parse($cue.Duration, [cultureinfo]::InvariantCulture)
    $fadeStart = ($duration - 0.04).ToString('0.000', [cultureinfo]::InvariantCulture)
    $fade = "afade=t=out:st=${fadeStart}:d=0.04:curve=tri"
    & $ffmpeg -v error -y -f lavfi -i $expression -af $fade -c:a pcm_s16le (Join-Path $audio "$name.wav")
    if ($LASTEXITCODE -ne 0) { throw "Audio generation failed for $name" }
}

# Whole cycles over twelve seconds keep the fan and electrical modulators
# phase-coherent when the file wraps. The shared motor is a separate mono loop.
$loops = [ordered]@{
    ambience = '0.067*sin(2*PI*48*t)*(0.72+0.28*sin(2*PI*t/12))+0.023*sin(2*PI*97*t)+0.016*sin(2*PI*173*t+1.1*sin(2*PI*t/3))|0.062*sin(2*PI*48*t)*(0.72+0.28*cos(2*PI*t/12))+0.020*sin(2*PI*101*t)+0.013*sin(2*PI*179*t+1.1*sin(2*PI*t/3))'
    'ambience-testing' = '0.058*sin(2*PI*54*t)*(0.70+0.30*cos(2*PI*t/4))+0.025*sin(2*PI*108*t+1.6*sin(2*PI*3*t))+0.011*sin(2*PI*241*t+1.2*sin(2*PI*t/6))|0.055*sin(2*PI*54*t)*(0.73+0.27*sin(2*PI*t/4))+0.022*sin(2*PI*109*t+1.2*sin(2*PI*3*t))+0.010*sin(2*PI*247*t+1.2*sin(2*PI*t/6))'
    'ambience-containment' = '0.060*sin(2*PI*39*t)*(0.66+0.34*sin(2*PI*t/6))+0.021*sin(2*PI*78*t+0.8*sin(2*PI*t/4))+0.015*sin(2*PI*156*t+1.1*sin(2*PI*2*t))|0.059*sin(2*PI*39*t)*(0.68+0.32*cos(2*PI*t/6))+0.023*sin(2*PI*79*t+0.8*sin(2*PI*t/4))+0.014*sin(2*PI*157*t+1.1*sin(2*PI*2*t))'
    machine = '0.27*sin(2*PI*55*t)*(0.67+0.23*sin(2*PI*6*t))+0.10*sin(2*PI*110*t+0.7*sin(2*PI*6*t))+0.056*sin(2*PI*167*t+0.6*sin(2*PI*3*t))'
}
foreach ($name in $loops.Keys) {
    $expression = "aevalsrc=exprs='$($loops[$name])':s=48000:d=12"
    & $ffmpeg -v error -y -f lavfi -i $expression -c:a libvorbis -q:a 6 (Join-Path $audio "$name.ogg")
    if ($LASTEXITCODE -ne 0) { throw "Audio generation failed for $name" }
}
