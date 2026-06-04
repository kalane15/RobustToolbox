using System;
using System.IO;
using System.Net;
using Xilium.CefGlue;

namespace Robust.Client.WebView.Cef
{
    internal interface IRequestResult
    {
        CefResourceHandler MakeHandler();
    }

    internal sealed class RequestResultStream : IRequestResult
    {
        private readonly Stream _stream;
        private readonly HttpStatusCode _code;
        private readonly string _contentType;

        public RequestResultStream(Stream stream, string contentType, HttpStatusCode code)
        {
            _stream = stream;
            _code = code;
            _contentType = contentType;
        }

        public CefResourceHandler MakeHandler()
        {
            return new Handler(_stream, _contentType, _code);
        }

        private sealed class Handler : CefResourceHandler
        {
            // TODO: async
            // TODO: exception handling

            private readonly Stream _stream;
            private readonly HttpStatusCode _code;
            private readonly string _contentType;
            //SW cutscene start
            private long? _rangeStart;
            private long? _rangeEnd;
            private long? _bytesRemaining;
            //SW cutscene end

            public Handler(Stream stream, string contentType, HttpStatusCode code)
            {
                _stream = stream;
                _code = code;
                _contentType = contentType;
            }

            protected override bool Open(CefRequest request, out bool handleRequest, CefCallback callback)
            {
                //SW cutscene start
                TryApplyRange(request.GetHeaderByName("Range"));
                //SW cutscene end
                handleRequest = true;
                return true;
            }

            protected override void GetResponseHeaders(CefResponse response, out long responseLength, out string? redirectUrl)
            {
                //SW cutscene start
                response.MimeType = _contentType;
                response.SetHeaderByName("Accept-Ranges", "bytes", true);

                if (_stream.CanSeek && _rangeStart is { } rangeStart && _rangeEnd is { } rangeEnd)
                {
                    var length = rangeEnd - rangeStart + 1;

                    response.Status = (int) HttpStatusCode.PartialContent;
                    response.StatusText = HttpStatusCode.PartialContent.ToString();
                    response.SetHeaderByName("Content-Range", $"bytes {rangeStart}-{rangeEnd}/{_stream.Length}", true);
                    response.SetHeaderByName("Content-Length", length.ToString(), true);
                    responseLength = length;
                }
                else if (_stream.CanSeek)
                {
                    response.Status = (int) _code;
                    response.StatusText = _code.ToString();
                    response.SetHeaderByName("Content-Length", _stream.Length.ToString(), true);
                    responseLength = _stream.Length;
                }
                else
                {
                    response.Status = (int) _code;
                    response.StatusText = _code.ToString();
                    responseLength = -1;
                }
                //SW cutscene end

                redirectUrl = default;
            }

            protected override bool Skip(long bytesToSkip, out long bytesSkipped, CefResourceSkipCallback callback)
            {
                if (!_stream.CanSeek)
                {
                    bytesSkipped = -2;
                    return false;
                }

                //SW cutscene start
                if (_rangeStart is { } rangeStart && _stream.Position == rangeStart && bytesToSkip == rangeStart)
                {
                    bytesSkipped = bytesToSkip;
                    return true;
                }

                var startPosition = _stream.Position;
                _stream.Seek(bytesToSkip, SeekOrigin.Current);
                bytesSkipped = _stream.Position - startPosition;
                //SW cutscene end
                return true;
            }

            protected override bool Read(Span<byte> response, out int bytesRead, CefResourceReadCallback callback)
            {
                //SW cutscene start
                if (_bytesRemaining is <= 0)
                {
                    bytesRead = 0;
                    return false;
                }

                if (_bytesRemaining is { } remaining && remaining < response.Length)
                    response = response[..(int) remaining];

                bytesRead = _stream.Read(response);
                if (_bytesRemaining != null)
                    _bytesRemaining -= bytesRead;
                //SW cutscene end

                return bytesRead != 0;
            }

            protected override void Cancel()
            {
            }

            protected override void Dispose(bool disposing)
            {
                base.Dispose(disposing);

                _stream.Dispose();
            }

            //SW cutscene start
            private void TryApplyRange(string rangeHeader)
            {
                if (!_stream.CanSeek || string.IsNullOrWhiteSpace(rangeHeader))
                    return;

                const string prefix = "bytes=";
                if (!rangeHeader.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return;

                var range = rangeHeader[prefix.Length..];
                var separator = range.IndexOf('-');
                if (separator < 0)
                    return;

                var startText = range[..separator];
                var endText = range[(separator + 1)..];
                var streamLength = _stream.Length;

                long start;
                long end;
                if (startText.Length == 0)
                {
                    if (!long.TryParse(endText, out var suffixLength) || suffixLength <= 0)
                        return;

                    start = Math.Max(0, streamLength - suffixLength);
                    end = streamLength - 1;
                }
                else
                {
                    if (!long.TryParse(startText, out start) || start < 0)
                        return;

                    if (endText.Length == 0)
                    {
                        end = streamLength - 1;
                    }
                    else if (!long.TryParse(endText, out end))
                    {
                        return;
                    }
                }

                if (start >= streamLength || end < start)
                    return;

                end = Math.Min(end, streamLength - 1);
                _stream.Seek(start, SeekOrigin.Begin);
                _rangeStart = start;
                _rangeEnd = end;
                _bytesRemaining = end - start + 1;
            }
            //SW cutscene end
        }
    }
}
