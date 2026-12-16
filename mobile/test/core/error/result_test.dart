import 'package:flutter_test/flutter_test.dart';
import 'package:logitrack_mobile/core/error/api_failure.dart';
import 'package:logitrack_mobile/core/error/result.dart';

void main() {
  test('Success conserva su valor', () {
    const result = Success<String>('pedido');

    expect(result.value, 'pedido');
  });

  test('Failure conserva el ApiFailure', () {
    const failure = ApiFailure(
      message: 'No encontrado',
      statusCode: 404,
      code: 'order.not_found',
    );
    const result = Failure<String>(failure);

    expect(result.error, failure);
  });
}
