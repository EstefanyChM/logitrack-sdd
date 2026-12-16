import 'package:dio/dio.dart';

import '../storage/token_storage.dart';

class AuthInterceptor extends Interceptor {
  AuthInterceptor(this._tokenStorage);

  final TokenStorage _tokenStorage;

  @override
  Future<void> onRequest(
    RequestOptions options,
    RequestInterceptorHandler handler,
  ) async {
    final token = await _tokenStorage.readToken();
    final hasAuthorization = options.headers.keys.any(
      (key) => key.toLowerCase() == 'authorization',
    );
    if (token != null && token.isNotEmpty && !hasAuthorization) {
      options.headers['Authorization'] = 'Bearer $token';
    }
    handler.next(options);
  }
}
