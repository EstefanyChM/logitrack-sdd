import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../config/app_config.dart';
import '../interceptors/auth_interceptor.dart';
import '../interceptors/error_interceptor.dart';
import '../storage/token_storage.dart';

final dioProvider = Provider<Dio>((ref) {
  final config = ref.watch(appConfigProvider);
  final tokenStorage = ref.watch(tokenStorageProvider);
  final dio = Dio(
    BaseOptions(baseUrl: config.baseUrl),
  );
  dio.interceptors.add(AuthInterceptor(tokenStorage));
  dio.interceptors.add(ErrorInterceptor());
  return dio;
});
