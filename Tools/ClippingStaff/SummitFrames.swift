import Foundation
import AVFoundation
import CoreVideo
import ImageIO

// macOS-only export utility. Captures come from the Unity Game View; audio is its offline mix.
let base=URL(fileURLWithPath:CommandLine.arguments[1],isDirectory:true)
let out=URL(fileURLWithPath:CommandLine.arguments[2])
let names=try FileManager.default.contentsOfDirectory(atPath:base.path)
let count=CommandLine.arguments.count>3 ? Int(CommandLine.arguments[3])! : names.filter{ $0.count==8 && $0.hasSuffix(".jpg") && Int($0.prefix(4)) != nil }.count
precondition(count>0)
for frame in 0..<count {
    guard names.contains(String(format:"%04d.jpg",frame)) else {fatalError("Missing frame \(frame)")}
}
let fps:Int32=30
let head=CGImageSourceCreateWithURL(base.appendingPathComponent("0000.jpg") as CFURL,nil)!
let frame0=CGImageSourceCreateImageAtIndex(head,0,nil)!
let width=frame0.width,height=frame0.height
guard !FileManager.default.fileExists(atPath:out.path) else{fatalError("Choose a fresh output name")}
let writer=try AVAssetWriter(outputURL:out,fileType:.mp4)
let video=AVAssetWriterInput(mediaType:.video,outputSettings:[
    AVVideoCodecKey:AVVideoCodecType.h264,AVVideoWidthKey:width,AVVideoHeightKey:height,
    AVVideoCompressionPropertiesKey:[AVVideoAverageBitRateKey:(width>1280 ? 14_500_000 : 8_000_000),
        AVVideoExpectedSourceFrameRateKey:Int(fps),AVVideoMaxKeyFrameIntervalKey:30,
        AVVideoProfileLevelKey:AVVideoProfileLevelH264HighAutoLevel]])
video.expectsMediaDataInRealTime=false
let attrs:[String:Any]=[kCVPixelBufferPixelFormatTypeKey as String:kCVPixelFormatType_32BGRA,
    kCVPixelBufferWidthKey as String:width,kCVPixelBufferHeightKey as String:height,
    kCVPixelBufferCGImageCompatibilityKey as String:true,kCVPixelBufferCGBitmapContextCompatibilityKey as String:true]
let adaptor=AVAssetWriterInputPixelBufferAdaptor(assetWriterInput:video, sourcePixelBufferAttributes:attrs)
writer.add(video)
let hasAudio=FileManager.default.fileExists(atPath:base.appendingPathComponent("mix.wav").path)
var reader:AVAssetReader?
var pcm:AVAssetReaderTrackOutput?
var audio:AVAssetWriterInput?
if hasAudio {
    let asset=AVURLAsset(url:base.appendingPathComponent("mix.wav"))
    let track=asset.tracks(withMediaType:.audio).first!
    let decoder=try AVAssetReader(asset:asset)
    let output=AVAssetReaderTrackOutput(track:track,outputSettings:[
        AVFormatIDKey:kAudioFormatLinearPCM,AVLinearPCMBitDepthKey:16,
        AVLinearPCMIsBigEndianKey:false,AVLinearPCMIsFloatKey:false,AVLinearPCMIsNonInterleaved:false])
    decoder.add(output)
    let input=AVAssetWriterInput(mediaType:.audio,outputSettings:[
        AVFormatIDKey:kAudioFormatMPEG4AAC,AVNumberOfChannelsKey:2,AVSampleRateKey:48000,
        AVEncoderBitRateKey:192000])
    input.expectsMediaDataInRealTime=false
    writer.add(input)
    reader=decoder;pcm=output;audio=input
}
guard writer.startWriting(),reader?.startReading() ?? true else {fatalError("Cannot open media")}
writer.startSession(atSourceTime:.zero)
let colorSpace=CGColorSpace(name:CGColorSpace.sRGB)!
let pool=adaptor.pixelBufferPool!
let pending=DispatchGroup()
if let audio=audio,let pcm=pcm {
pending.enter()
var ended=false
audio.requestMediaDataWhenReady(on:DispatchQueue(label:"sound.render")){
    while audio.isReadyForMoreMediaData && !ended{
        if let buf=pcm.copyNextSampleBuffer(){
            if !audio.append(buf){fatalError(writer.error!.localizedDescription)}
        }else{
            ended=true;audio.markAsFinished();pending.leave()
        }
    }
}
}
pending.enter()
var n=0
video.requestMediaDataWhenReady(on:DispatchQueue(label:"scene.render")){
    while video.isReadyForMoreMediaData && n<count {
        autoreleasepool{
            let file=base.appendingPathComponent(String(format:"%04d.jpg",n))
            let source=CGImageSourceCreateWithURL(file as CFURL,nil)!
            let image=CGImageSourceCreateImageAtIndex(source,0,nil)!
            precondition(image.width==width && image.height==height)
            var buffer:CVPixelBuffer?
            precondition(CVPixelBufferPoolCreatePixelBuffer(nil,pool,&buffer)==kCVReturnSuccess)
            let b=buffer!
            CVPixelBufferLockBaseAddress(b,[])
            let context=CGContext(data:CVPixelBufferGetBaseAddress(b),width:width,height:height,bitsPerComponent:8,
                 bytesPerRow:CVPixelBufferGetBytesPerRow(b),space:colorSpace,
                 bitmapInfo:CGImageAlphaInfo.premultipliedFirst.rawValue | CGBitmapInfo.byteOrder32Little.rawValue)!
            context.draw(image,in:CGRect(x:0,y:0,width:width,height:height))
            CVPixelBufferUnlockBaseAddress(b,[])
            guard adaptor.append(b,withPresentationTime:CMTime(value:CMTimeValue(n),timescale:fps)) else{
                fatalError(writer.error!.localizedDescription)
            }
            n+=1
            if n==count {video.markAsFinished();pending.leave()}
        }
    }
}
if pending.wait(timeout:.now()+150) != .success{fatalError("Media timeout \(String(describing:writer.error))")}
writer.endSession(atSourceTime:CMTime(value:CMTimeValue(count),timescale:fps))
let ready=DispatchSemaphore(value:0)
writer.finishWriting{ready.signal()}
ready.wait()
guard writer.status == .completed else {fatalError("\(String(describing:writer.error))")}
let result=AVURLAsset(url:out)
let picture=result.tracks(withMediaType:.video)[0]
let sound=result.tracks(withMediaType:.audio).first?.timeRange.duration.seconds ?? 0
let seconds=result.duration.seconds
print("frames=\(count) size=\(picture.naturalSize) fps=\(picture.nominalFrameRate) duration=\(seconds) audio=\(sound)")
precondition(abs(seconds-Double(count)/Double(fps))<0.04)
let probe=AVAssetImageGenerator(asset:result)
probe.requestedTimeToleranceBefore = .zero
probe.requestedTimeToleranceAfter = .zero
for frame in [0,count/4,count/2,count*3/4,count-1] {
    let sample=try probe.copyCGImage(at:CMTime(value:CMTimeValue(frame),timescale:fps),actualTime:nil)
    precondition(sample.width==width && sample.height==height)
}
print("verified five decoded frames")
