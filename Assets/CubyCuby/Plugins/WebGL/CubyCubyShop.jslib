mergeInto(LibraryManager.library, {
  CubyCubyAskKey: function (message) {
    var text = window.prompt(UTF8ToString(message), "") || "";
    var size = lengthBytesUTF8(text) + 1;
    var buffer = _malloc(size);
    stringToUTF8(text, buffer, size);
    return buffer;
  }
});
