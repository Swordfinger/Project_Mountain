import Foundation
import AVFoundation
import CoreVideo
import ImageIO

// macOS-only export utility. Captures come from the Unity Game View; audio is its offline mix.
let base=URL(fileURLWithPath:CommandLine.arguments[1],isDirectory:true)
let out=URL(fileURLWithPath:CommandLine.arguments[2])
let count=Int(CommandLine.arguments[3])!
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
let audioAsset=AVURLAsset(url:base.appendingPathComponent("mix.wav"))
let track=audioAsset.tracks(withMediaType:.audio).first!
let reader=try AVAssetReader(asset:audioAsset)
let pcm=AVAssetReaderTrackOutput(track:track,outputSettings:[
    AVFormatIDKey:kAudioFormatLinearPCM,AVLinearPCMBitDepthKey:16,
    AVLinearPCMIsBigEndianKey:false,AVLinearPCMIsFloatKey:false,AVLinearPCMIsNonInterleaved:false])
reader.add(pcm)
let audio=AVAssetWriterInput(mediaType:.audio,outputSettings:[
    AVFormatIDKey:kAudioFormatMPEG4AAC,AVNumberOfChannelsKey:2,AVSampleRateKey:48000,
    AVEncoderBitRateKey:192000])
audio.expectsMediaDataInRealTime=false
writer.add(audio)
guard writer.startWriting(),reader.startReading() else{fatalError("Cannot open media")}
writer.startSession(atSourceTime:.zero)
let colorSpace=CGColorSpace(name:CGColorSpace.sRGB)!
let pool=adaptor.pixelBufferPool!
let pending=DispatchGroup()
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
let soundtrack=result.tracks(withMediaType:.audio)[0]
print("video \(picture.naturalSize) \(picture.nominalFrameRate) fps duration=\(result.duration.seconds); audio=\(soundtrack.timeRange.duration.seconds)s")
let probe=AVAssetImageGenerator(asset:result)
probe.requestedTimeToleranceBefore = .zero
probe.requestedTimeToleranceAfter = .zero
for t in [1,6,9,15,19,26,31,34] where t*30 < count {
    let sample=try probe.copyCGImage(at:CMTime(value:CMTimeValue(t),timescale:1),actualTime:nil)
    let url=base.appendingPathComponent("check-\(t).png")
    let img=CGImageDestinationCreateWithURL(url as CFURL,"public.png" as CFString,1,nil)!
    CGImageDestinationAddImage(img,sample,nil);precondition(CGImageDestinationFinalize(img))
}


