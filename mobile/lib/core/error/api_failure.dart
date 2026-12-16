class ApiFailure implements Exception {
  const ApiFailure({
    required this.message,
    this.statusCode,
    this.code,
    this.title,
    this.detail,
    this.validationErrors = const <String, List<String>>{},
  });

  final String message;
  final int? statusCode;
  final String? code;
  final String? title;
  final String? detail;
  final Map<String, List<String>> validationErrors;

  @override
  String toString() => message;
}
